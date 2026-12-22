using System.Text;
using NKaspa.Crypto;
using NKaspa.DataEncoders;
using NKaspa.Policy;
using NKaspa.RPC;
using Xunit;

namespace NKaspa.Tests
{
    /// <summary>
    /// Task vectors for a script-hash bounty.
    /// The script hash is unkeyed BLAKE2b-256, the locking script is OP_BLAKE2B, the 32-byte hash, OP_EQUAL,
    /// and the address version is 0x08. That is Kaspa pay-to-script-hash.
    /// </summary>
    public class ScriptSpendTests
    {
        private const string SecretA = "0000000000000000000000000000000000000000000000000000000000000003";
        private const ulong BountySompi = 12_000_000;
        private const ulong LockTime = 1000;

        // Version 0x08 bech32 of the unkeyed BLAKE2b-256 below. The all-zero script hash is the rusty-kaspa vector in KaspaAddressTests.
        private const string LockingScriptHex = "aa20c0aa0ee6d3ace09af40227f4f627872c4bbcc871dc5ffd76d0397e71e604491487";
        private const string MainnetScriptAddress = "kaspa:prq25rhx6wkwpxh5qgnlfa38sukyh0xgw8w9lltk6quhuu0xq3y3gexp4uwnx";
        private const string TestnetScriptAddress = "kaspatest:prq25rhx6wkwpxh5qgnlfa38sukyh0xgw8w9lltk6quhuu0xq3y3gcq8wnszz";

        [Fact]
        public void Redeem_script_address_matches_the_pay_to_script_hash_vector()
        {
            using var key = Key.Parse(SecretA);
            var redeem = BountyRedeem(key);
            var hash = Hashes.Blake2b256(redeem.ToBytes());
            Assert.Equal(hash, redeem.GetScriptHash());

            var locking = Script.PayToScriptHash(redeem);
            Assert.Equal(35, locking.Length);
            Assert.Equal((byte)OpcodeType.OP_BLAKE2B, locking.ToBytes()[0]);
            Assert.Equal((byte)OpcodeType.OP_DATA_32, locking.ToBytes()[1]);
            Assert.Equal(hash.ToBytes(), locking.ToBytes().AsSpan(2, 32).ToArray());
            Assert.Equal((byte)OpcodeType.OP_EQUAL, locking.ToBytes()[34]);
            Assert.Equal(LockingScriptHex, Encoders.Hex.EncodeData(locking.ToBytes()));

            var mainnet = new KaspaScriptHashAddress(redeem.GetScriptHash(), Network.Mainnet);
            var testnet = new KaspaScriptHashAddress(redeem.GetScriptHash(), Network.Testnet);
            Assert.StartsWith("kaspa:p", mainnet.ToString(), StringComparison.Ordinal);
            Assert.StartsWith("kaspatest:p", testnet.ToString(), StringComparison.Ordinal);
            Assert.Equal(mainnet.Payload, testnet.Payload);
            Assert.Equal(MainnetScriptAddress, mainnet.ToString());
            Assert.Equal(TestnetScriptAddress, testnet.ToString());
            Assert.Equal(locking.ToBytes(), mainnet.ScriptPubKey.Script);
        }

        [Fact]
        public void Twelve_hundredths_kas_pays_the_script_and_a_smaller_amount_is_rejected()
        {
            using var payer = Key.Parse(SecretA);
            var redeem = BountyRedeem(payer);
            var scriptAddress = new KaspaScriptHashAddress(redeem.GetScriptHash(), Network.Mainnet);
            var coin = PayerCoin(payer, 100_000_000);
            var payload = Encoding.ASCII.GetBytes("TUWE1:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef");

            var plain = PayerBuilder(payer, coin)
                .Send(scriptAddress, new Money(BountySompi))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee()
                .BuildTransaction(true);
            var withPayload = PayerBuilder(payer, coin)
                .SetPayload(payload)
                .Send(scriptAddress, new Money(BountySompi))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee()
                .BuildTransaction(true);

            Assert.Equal(BountySompi, plain.Outputs[0].Value.Sompi);
            Assert.Equal(BountySompi, withPayload.Outputs[0].Value.Sompi);
            Assert.Equal(scriptAddress.ScriptPubKey, plain.Outputs[0].ScriptPublicKey);
            Assert.Equal(scriptAddress.ScriptPubKey, withPayload.Outputs[0].ScriptPublicKey);
            Assert.Equal(payer.PubKey.GetScriptPubKey(), plain.Outputs[1].ScriptPublicKey);
            Assert.Equal(payload, withPayload.Payload);
            Assert.NotEqual(plain.GetId(), withPayload.GetId());
            Assert.True(MassCalculator.Calculate(withPayload, new[] { coin.Utxo }).ComputeMass
                > MassCalculator.Calculate(plain, new[] { coin.Utxo }).ComputeMass);
            Assert.True(plain.Verify(new[] { coin.Utxo }));
            Assert.True(withPayload.Verify(new[] { coin.Utxo }));

            var small = PayerBuilder(payer, coin)
                .Send(scriptAddress, new Money(1_000_000))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee();
            var rejected = Assert.Throws<KaspaTransactionBuilderException>(() => small.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, rejected.Reason);
            Assert.Equal(Money.Zero, small.ChangeFoldedIntoFee);
        }

        [Fact]
        public void Script_spend_verifies_and_keeps_the_timelock_bytes()
        {
            using var key = Key.Parse(SecretA);
            var redeem = BountyRedeem(key);
            var aux = Aux(9);
            var coin = ScriptCoin(redeem, BountySompi);
            var spent = SpendBack(key, coin, redeem, aux, LockTime, sign: true);

            Assert.Equal(LockTime, spent.LockTime);
            Assert.Equal(0UL, spent.Inputs[0].Sequence);
            var signatureBytes = spent.Inputs[0].SignatureScript.ToBytes();
            var redeemBytes = redeem.ToBytes();
            Assert.True(signatureBytes.AsSpan(signatureBytes.Length - redeemBytes.Length).SequenceEqual(redeemBytes));
            Assert.True(spent.Inputs[0].SignatureScript.Length > 66);
            Assert.Equal(5_000_000UL, spent.Outputs[0].Value.Sompi);
            Assert.Equal(key.PubKey.GetScriptPubKey(), spent.Outputs[0].ScriptPublicKey);
            Assert.True(spent.Verify(new[] { coin.Utxo }));

            var again = SpendBack(key, coin, redeem, aux, LockTime, sign: true);
            Assert.Equal(spent.Inputs[0].SignatureScript.ToBytes(), again.Inputs[0].SignatureScript.ToBytes());
            Assert.Equal(spent.GetId(), again.GetId());
        }

        [Fact]
        public void Wrong_redeem_byte_and_bad_signature_fail_before_a_transaction_is_returned()
        {
            using var key = Key.Parse(SecretA);
            var redeem = BountyRedeem(key);
            var coin = ScriptCoin(redeem, 100_000_000);
            var broken = redeem.ToBytes();
            broken[4] ^= 0x01;
            var badRedeem = new Script(broken);
            var pushes = Script.SignatureScript(new SchnorrSignature(new byte[64]), SigHashType.All);
            var builder = new TransactionBuilder()
                .Send(key.GetAddress(Network.Mainnet), new Money(99_000_000))
                .SetChange(key.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee();
            var mismatch = Assert.Throws<ArgumentException>(() => builder.AddScriptSpend(coin, badRedeem, pushes));
            Assert.Equal("redeemScript", mismatch.ParamName);
            Assert.Equal(Money.Zero, builder.ChangeFoldedIntoFee);

            var failing = new TransactionBuilder()
                .AddScriptSpend(coin, redeem, pushes)
                .SetLockTime(LockTime)
                .Send(key.GetAddress(Network.Mainnet), new Money(99_000_000))
                .SetChange(key.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee();
            var rejected = Assert.Throws<KaspaTransactionBuilderException>(() => failing.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.ScriptRejected, rejected.Reason);
            Assert.Equal(0, rejected.InputIndex);
            Assert.Equal("Script verification failed before broadcast.", rejected.Message);
            Assert.Equal(Money.Zero, failing.ChangeFoldedIntoFee);

            var early = new TransactionBuilder()
                .AddScriptSpend(coin, redeem, pushes)
                .SetLockTime(LockTime - 1)
                .Send(key.GetAddress(Network.Mainnet), new Money(5_000_000))
                .SetChange(key.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee();
            var draft = early.BuildTransaction(false);
            var hash = draft.GetSignatureHash(0, coin.Utxo, SigHashType.All);
            early.SetScriptSignaturePushes(coin.Outpoint, Script.SignatureScript(key.SignSchnorr(hash.ToBytes(), Aux(9)), SigHashType.All));
            var tooEarly = Assert.Throws<KaspaTransactionBuilderException>(() => early.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.ScriptRejected, tooEarly.Reason);
            Assert.Equal(Money.Zero, early.ChangeFoldedIntoFee);
        }

        [Fact]
        public void Schnorr_auxiliary_randomness_repeats_the_signature_and_not_the_id_algorithm()
        {
            using var payer = Key.Parse(SecretA);
            var coin = PayerCoin(payer, 100_000_000);
            var aux = Aux(4);
            var other = Aux(5);
            var first = SignedPayment(payer, coin, aux);
            var second = SignedPayment(payer, coin, aux);
            var third = SignedPayment(payer, coin, other);

            Assert.Equal(first.Inputs[0].SignatureScript.ToBytes(), second.Inputs[0].SignatureScript.ToBytes());
            Assert.NotEqual(first.Inputs[0].SignatureScript.ToBytes(), third.Inputs[0].SignatureScript.ToBytes());
            Assert.Equal(first.GetId(), second.GetId());
            Assert.Equal(first.GetId(), third.GetId());
            Assert.True(first.Verify(new[] { coin.Utxo }));
            Assert.True(third.Verify(new[] { coin.Utxo }));
        }

        [Fact]
        public async Task Script_address_utxo_returns_its_own_locking_script()
        {
            using var key = Key.Parse(SecretA);
            var redeem = BountyRedeem(key);
            var scriptAddress = new KaspaScriptHashAddress(redeem.GetScriptHash(), Network.Testnet).ToString();
            var ordinary = key.GetAddress(Network.Testnet).ToString();
            var scriptHex = Encoders.Hex.EncodeData(Script.PayToScriptHash(redeem).ToBytes());
            var ordinaryHex = Encoders.Hex.EncodeData(key.PubKey.GetScriptPubKey().Script);
            var channel = new RecordingChannel();
            var client = new KaspaWrpcJsonClient(channel);
            channel.Handler = request =>
            {
                using var doc = System.Text.Json.JsonDocument.Parse(request);
                var id = doc.RootElement.GetProperty("id").GetInt64();
                return "{\"id\":" + id + ",\"method\":\"getUtxosByAddresses\",\"params\":{\"entries\":["
                    + Entry(scriptAddress, scriptHex, 1, BountySompi)
                    + ","
                    + Entry(ordinary, ordinaryHex, 2, 50_000_000)
                    + "]}}";
            };

            var utxos = await client.GetUtxosByAddressesAsync(new[] { scriptAddress, ordinary });
            Assert.Contains(scriptAddress, channel.LastRequest, StringComparison.Ordinal);
            Assert.Contains(ordinary, channel.LastRequest, StringComparison.Ordinal);
            Assert.Equal(2, utxos.Count);
            Assert.Equal(scriptAddress, utxos[0].Address);
            Assert.Equal(Script.PayToScriptHash(redeem).ToBytes(), utxos[0].Entry.ScriptPublicKey.Script);
            Assert.Equal(BountySompi, utxos[0].Entry.Amount.Sompi);
            Assert.Equal(ordinary, utxos[1].Address);
            Assert.Equal(key.PubKey.GetScriptPubKey().Script, utxos[1].Entry.ScriptPublicKey.Script);
        }

        private static Transaction SpendBack(Key key, Coin coin, Script redeem, byte[] aux, ulong lockTime, bool sign)
        {
            var placeholder = Script.SignatureScript(new SchnorrSignature(new byte[64]), SigHashType.All);
            var builder = new TransactionBuilder()
                .AddScriptSpend(coin, redeem, placeholder)
                .SetLockTime(lockTime)
                .Send(key.GetAddress(Network.Mainnet), new Money(5_000_000))
                .SetChange(key.GetAddress(Network.Mainnet))
                .SendMinimumRelayFee();
            var draft = builder.BuildTransaction(false);
            Assert.Equal(lockTime, draft.LockTime);
            Assert.Equal(1, draft.Inputs[0].SigOpCount);
            var hash = draft.GetSignatureHash(0, coin.Utxo, SigHashType.All);
            builder.SetScriptSignaturePushes(coin.Outpoint, Script.SignatureScript(key.SignSchnorr(hash.ToBytes(), aux), SigHashType.All));
            var tx = builder.BuildTransaction(sign);
            Assert.Equal(draft.GetId(), tx.GetId());
            return tx;
        }

        private static Transaction SignedPayment(Key payer, Coin coin, byte[] aux)
        {
            return new TransactionBuilder()
                .SetSchnorrAuxRand(aux)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payer.GetAddress(Network.Mainnet), new Money(40_000_000))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendFees(new Money(1_000_000))
                .BuildTransaction(true);
        }

        private static TransactionBuilder PayerBuilder(Key payer, Coin coin)
        {
            return new TransactionBuilder().AddKeys(payer).AddCoins(coin);
        }

        private static Coin PayerCoin(Key payer, ulong sompi)
        {
            return new Coin(new OutPoint(new uint256(11), 0), new UtxoEntry(sompi, payer.PubKey.GetScriptPubKey(), 10, false));
        }

        private static Coin ScriptCoin(Script redeem, ulong sompi)
        {
            return new Coin(new OutPoint(new uint256(12), 1), new UtxoEntry(sompi, ScriptPubKey.PayToScriptHash(redeem), 20, false));
        }

        private static Script BountyRedeem(Key key)
        {
            // Kaspa OP_CHECKLOCKTIMEVERIFY consumes its operand, so the signature stays under the public key.
            return new ScriptBuilder()
                .AddInt64((long)LockTime)
                .AddOp(OpcodeType.OP_CHECKLOCKTIMEVERIFY)
                .AddData(key.PubKey.ToBytes())
                .AddOp(OpcodeType.OP_CHECKSIG)
                .ToScript();
        }

        private static byte[] Aux(byte mark)
        {
            var aux = new byte[32];
            aux[0] = mark;
            return aux;
        }

        private static string Entry(string address, string scriptHex, int index, ulong amount)
        {
            return "{\"address\":\"" + address + "\",\"outpoint\":{\"transactionId\":\"" + new uint256((ulong)index) + "\",\"index\":0},\"utxoEntry\":{\"amount\":" + amount.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"scriptPublicKey\":{\"version\":0,\"script\":\"" + scriptHex + "\"},\"blockDaaScore\":20,\"isCoinbase\":false}}";
        }

        private sealed class RecordingChannel : IKaspaJsonChannel
        {
            public string LastRequest { get; private set; } = string.Empty;

            public Func<string, string> Handler { get; set; } = _ => throw new InvalidOperationException("No handler.");

            public Task<string> ExchangeAsync(string requestJson, CancellationToken cancellationToken = default)
            {
                LastRequest = requestJson;
                return Task.FromResult(Handler(requestJson));
            }
        }
    }
}
