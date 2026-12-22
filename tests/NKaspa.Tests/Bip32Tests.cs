using NKaspa.Crypto;
using NKaspa.DataEncoders;
using Xunit;

namespace NKaspa.Tests
{
    /// <summary>
    /// Chains are the five test vectors of
    /// https://github.com/bitcoin/bips/blob/master/bip-0032.mediawiki .
    /// Kaspa version bytes are rusty-kaspa wallet/bip32 Prefix:
    /// kprv 0x038f2ef4, kpub 0x038f332e, ktrv 0x03909e07, ktub 0x0390a241.
    /// </summary>
    public class Bip32Tests
    {
        [Fact]
        public void Ripemd160_matches_the_empty_abc_and_message_digest_vectors()
        {
            Assert.Equal("9c1185a5c5e9fc54612808977ee8f548b2258d31", Hex(Ripemd160.Compute(ReadOnlySpan<byte>.Empty)));
            Assert.Equal("8eb208f7e05d987a9b044a8e98c6b087f15a0bfc", Hex(Ripemd160.Compute(Bytes("abc"))));
            Assert.Equal("5d0689ef49d2fae572b881b123a85ffa21595f36", Hex(Ripemd160.Compute(Bytes("message digest"))));
        }

        [Fact]
        public void Vector1()
        {
            AssertChain(
                "000102030405060708090a0b0c0d0e0f",
                "m",
                "xpub661MyMwAqRbcFtXgS5sYJABqqG9YLmC4Q1Rdap9gSE8NqtwybGhePY2gZ29ESFjqJoCu1Rupje8YtGqsefD265TMg7usUDFdp6W1EGMcet8",
                "xprv9s21ZrQH143K3QTDL4LXw2F7HEK3wJUD2nW2nRk4stbPy6cq3jPPqjiChkVvvNKmPGJxWUtg6LnF5kejMRNNU3TGtRBeJgk33yuGBxrMPHi",
                "m/0'",
                "xpub68Gmy5EdvgibQVfPdqkBBCHxA5htiqg55crXYuXoQRKfDBFA1WEjWgP6LHhwBZeNK1VTsfTFUHCdrfp1bgwQ9xv5ski8PX9rL2dZXvgGDnw",
                "xprv9uHRZZhk6KAJC1avXpDAp4MDc3sQKNxDiPvvkX8Br5ngLNv1TxvUxt4cV1rGL5hj6KCesnDYUhd7oWgT11eZG7XnxHrnYeSvkzY7d2bhkJ7",
                "m/0'/1",
                "xpub6ASuArnXKPbfEwhqN6e3mwBcDTgzisQN1wXN9BJcM47sSikHjJf3UFHKkNAWbWMiGj7Wf5uMash7SyYq527Hqck2AxYysAA7xmALppuCkwQ",
                "xprv9wTYmMFdV23N2TdNG573QoEsfRrWKQgWeibmLntzniatZvR9BmLnvSxqu53Kw1UmYPxLgboyZQaXwTCg8MSY3H2EU4pWcQDnRnrVA1xe8fs",
                "m/0'/1/2'",
                "xpub6D4BDPcP2GT577Vvch3R8wDkScZWzQzMMUm3PWbmWvVJrZwQY4VUNgqFJPMM3No2dFDFGTsxxpG5uJh7n7epu4trkrX7x7DogT5Uv6fcLW5",
                "xprv9z4pot5VBttmtdRTWfWQmoH1taj2axGVzFqSb8C9xaxKymcFzXBDptWmT7FwuEzG3ryjH4ktypQSAewRiNMjANTtpgP4mLTj34bhnZX7UiM",
                "m/0'/1/2'/2",
                "xpub6FHa3pjLCk84BayeJxFW2SP4XRrFd1JYnxeLeU8EqN3vDfZmbqBqaGJAyiLjTAwm6ZLRQUMv1ZACTj37sR62cfN7fe5JnJ7dh8zL4fiyLHV",
                "xprvA2JDeKCSNNZky6uBCviVfJSKyQ1mDYahRjijr5idH2WwLsEd4Hsb2Tyh8RfQMuPh7f7RtyzTtdrbdqqsunu5Mm3wDvUAKRHSC34sJ7in334",
                "m/0'/1/2'/2/1000000000",
                "xpub6H1LXWLaKsWFhvm6RVpEL9P4KfRZSW7abD2ttkWP3SSQvnyA8FSVqNTEcYFgJS2UaFcxupHiYkro49S8yGasTvXEYBVPamhGW6cFJodrTHy",
                "xprvA41z7zogVVwxVSgdKUHDy1SKmdb533PjDz7J6N6mV6uS3ze1ai8FHa8kmHScGpWmj4WggLyQjgPie1rFSruoUihUZREPSL39UNdE3BBDu76");
        }

        [Fact]
        public void Vector2()
        {
            AssertChain(
                "fffcf9f6f3f0edeae7e4e1dedbd8d5d2cfccc9c6c3c0bdbab7b4b1aeaba8a5a29f9c999693908d8a8784817e7b7875726f6c696663605d5a5754514e4b484542",
                "m",
                "xpub661MyMwAqRbcFW31YEwpkMuc5THy2PSt5bDMsktWQcFF8syAmRUapSCGu8ED9W6oDMSgv6Zz8idoc4a6mr8BDzTJY47LJhkJ8UB7WEGuduB",
                "xprv9s21ZrQH143K31xYSDQpPDxsXRTUcvj2iNHm5NUtrGiGG5e2DtALGdso3pGz6ssrdK4PFmM8NSpSBHNqPqm55Qn3LqFtT2emdEXVYsCzC2U",
                "m/0",
                "xpub69H7F5d8KSRgmmdJg2KhpAK8SR3DjMwAdkxj3ZuxV27CprR9LgpeyGmXUbC6wb7ERfvrnKZjXoUmmDznezpbZb7ap6r1D3tgFxHmwMkQTPH",
                "xprv9vHkqa6EV4sPZHYqZznhT2NPtPCjKuDKGY38FBWLvgaDx45zo9WQRUT3dKYnjwih2yJD9mkrocEZXo1ex8G81dwSM1fwqWpWkeS3v86pgKt",
                "m/0/2147483647'",
                "xpub6ASAVgeehLbnwdqV6UKMHVzgqAG8Gr6riv3Fxxpj8ksbH9ebxaEyBLZ85ySDhKiLDBrQSARLq1uNRts8RuJiHjaDMBU4Zn9h8LZNnBC5y4a",
                "xprv9wSp6B7kry3Vj9m1zSnLvN3xH8RdsPP1Mh7fAaR7aRLcQMKTR2vidYEeEg2mUCTAwCd6vnxVrcjfy2kRgVsFawNzmjuHc2YmYRmagcEPdU9",
                "m/0/2147483647'/1",
                "xpub6DF8uhdarytz3FWdA8TvFSvvAh8dP3283MY7p2V4SeE2wyWmG5mg5EwVvmdMVCQcoNJxGoWaU9DCWh89LojfZ537wTfunKau47EL2dhHKon",
                "xprv9zFnWC6h2cLgpmSA46vutJzBcfJ8yaJGg8cX1e5StJh45BBciYTRXSd25UEPVuesF9yog62tGAQtHjXajPPdbRCHuWS6T8XA2ECKADdw4Ef",
                "m/0/2147483647'/1/2147483646'",
                "xpub6ERApfZwUNrhLCkDtcHTcxd75RbzS1ed54G1LkBUHQVHQKqhMkhgbmJbZRkrgZw4koxb5JaHWkY4ALHY2grBGRjaDMzQLcgJvLJuZZvRcEL",
                "xprvA1RpRA33e1JQ7ifknakTFpgNXPmW2YvmhqLQYMmrj4xJXXWYpDPS3xz7iAxn8L39njGVyuoseXzU6rcxFLJ8HFsTjSyQbLYnMpCqE2VbFWc",
                "m/0/2147483647'/1/2147483646'/2",
                "xpub6FnCn6nSzZAw5Tw7cgR9bi15UV96gLZhjDstkXXxvCLsUXBGXPdSnLFbdpq8p9HmGsApME5hQTZ3emM2rnY5agb9rXpVGyy3bdW6EEgAtqt",
                "xprvA2nrNbFZABcdryreWet9Ea4LvTJcGsqrMzxHx98MMrotbir7yrKCEXw7nadnHM8Dq38EGfSh6dqA9QWTyefMLEcBYJUuekgW4BYPJcr9E7j");
        }

        [Fact]
        public void Vector3_keeps_leading_zeros()
        {
            AssertChain(
                "4b381541583be4423346c643850da4b320e46a87ae3d2a4e6da11eba819cd4acba45d239319ac14f863b8d5ab5a0d0c64d2e8a1e7d1457df2e5a3c51c73235be",
                "m",
                "xpub661MyMwAqRbcEZVB4dScxMAdx6d4nFc9nvyvH3v4gJL378CSRZiYmhRoP7mBy6gSPSCYk6SzXPTf3ND1cZAceL7SfJ1Z3GC8vBgp2epUt13",
                "xprv9s21ZrQH143K25QhxbucbDDuQ4naNntJRi4KUfWT7xo4EKsHt2QJDu7KXp1A3u7Bi1j8ph3EGsZ9Xvz9dGuVrtHHs7pXeTzjuxBrCmmhgC6",
                "m/0'",
                "xpub68NZiKmJWnxxS6aaHmn81bvJeTESw724CRDs6HbuccFQN9Ku14VQrADWgqbhhTHBaohPX4CjNLf9fq9MYo6oDaPPLPxSb7gwQN3ih19Zm4Y",
                "xprv9uPDJpEQgRQfDcW7BkF7eTya6RPxXeJCqCJGHuCJ4GiRVLzkTXBAJMu2qaMWPrS7AANYqdq6vcBcBUdJCVVFceUvJFjaPdGZ2y9WACViL4L");
        }

        [Fact]
        public void Vector4_keeps_leading_zeros()
        {
            AssertChain(
                "3ddd5602285899a946114506157c7997e5444528f3003f6134712147db19b678",
                "m",
                "xpub661MyMwAqRbcGczjuMoRm6dXaLDEhW1u34gKenbeYqAix21mdUKJyuyu5F1rzYGVxyL6tmgBUAEPrEz92mBXjByMRiJdba9wpnN37RLLAXa",
                "xprv9s21ZrQH143K48vGoLGRPxgo2JNkJ3J3fqkirQC2zVdk5Dgd5w14S7fRDyHH4dWNHUgkvsvNDCkvAwcSHNAQwhwgNMgZhLtQC63zxwhQmRv",
                "m/0'",
                "xpub69AUMk3qDBi3uW1sXgjCmVjJ2G6WQoYSnNHyzkmdCHEhSZ4tBok37xfFEqHd2AddP56Tqp4o56AePAgCjYdvpW2PU2jbUPFKsav5ut6Ch1m",
                "xprv9vB7xEWwNp9kh1wQRfCCQMnZUEG21LpbR9NPCNN1dwhiZkjjeGRnaALmPXCX7SgjFTiCTT6bXes17boXtjq3xLpcDjzEuGLQBM5ohqkao9G",
                "m/0'/1'",
                "xpub6BJA1jSqiukeaesWfxe6sNK9CCGaujFFSJLomWHprUL9DePQ4JDkM5d88n49sMGJxrhpjazuXYWdMf17C9T5XnxkopaeS7jGk1GyyVziaMt",
                "xprv9xJocDuwtYCMNAo3Zw76WENQeAS6WGXQ55RCy7tDJ8oALr4FWkuVoHJeHVAcAqiZLE7Je3vZJHxspZdFHfnBEjHqU5hG1Jaj32dVoS6XLT1");
        }

        [Fact]
        public void Public_derivation_matches_the_non_hardened_child_in_vector_2()
        {
            using var master = ExtKey.CreateFromSeed(Encoders.Hex.DecodeData("fffcf9f6f3f0edeae7e4e1dedbd8d5d2cfccc9c6c3c0bdbab7b4b1aeaba8a5a29f9c999693908d8a8784817e7b7875726f6c696663605d5a5754514e4b484542"));
            using var child = master.Derive(new KeyPath("m/0"));
            var fromPublic = master.Neuter().Derive(new KeyPath("m/0"));
            Assert.Equal(child.Neuter().ToBase58(HdKeyVersions.Xpub), fromPublic.ToBase58(HdKeyVersions.Xpub));
            Assert.Throws<InvalidOperationException>(() => master.Neuter().Derive(KeyPath.Harden(0)));
        }

        [Fact]
        public void Vector5_rejects_invalid_extended_keys()
        {
            var invalid = new[]
            {
                "xpub661MyMwAqRbcEYS8w7XLSVeEsBXy79zSzH1J8vCdxAZningWLdN3zgtU6LBpB85b3D2yc8sfvZU521AAwdZafEz7mnzBBsz4wKY5fTtTQBm",
                "xprv9s21ZrQH143K24Mfq5zL5MhWK9hUhhGbd45hLXo2Pq2oqzMMo63oStZzFGTQQD3dC4H2D5GBj7vWvSQaaBv5cxi9gafk7NF3pnBju6dwKvH",
                "xpub661MyMwAqRbcEYS8w7XLSVeEsBXy79zSzH1J8vCdxAZningWLdN3zgtU6Txnt3siSujt9RCVYsx4qHZGc62TG4McvMGcAUjeuwZdduYEvFn",
                "xprv9s21ZrQH143K24Mfq5zL5MhWK9hUhhGbd45hLXo2Pq2oqzMMo63oStZzFGpWnsj83BHtEy5Zt8CcDr1UiRXuWCmTQLxEK9vbz5gPstX92JQ",
                "xpub661MyMwAqRbcEYS8w7XLSVeEsBXy79zSzH1J8vCdxAZningWLdN3zgtU6N8ZMMXctdiCjxTNq964yKkwrkBJJwpzZS4HS2fxvyYUA4q2Xe4",
                "xprv9s21ZrQH143K24Mfq5zL5MhWK9hUhhGbd45hLXo2Pq2oqzMMo63oStZzFAzHGBP2UuGCqWLTAPLcMtD9y5gkZ6Eq3Rjuahrv17fEQ3Qen6J",
                "xprv9s2SPatNQ9Vc6GTbVMFPFo7jsaZySyzk7L8n2uqKXJen3KUmvQNTuLh3fhZMBoG3G4ZW1N2kZuHEPY53qmbZzCHshoQnNf4GvELZfqTUrcv",
                "xpub661no6RGEX3uJkY4bNnPcw4URcQTrSibUZ4NqJEw5eBkv7ovTwgiT91XX27VbEXGENhYRCf7hyEbWrR3FewATdCEebj6znwMfQkhRYHRLpJ",
                "xprv9s21ZrQH4r4TsiLvyLXqM9P7k1K3EYhA1kkD6xuquB5i39AU8KF42acDyL3qsDbU9NmZn6MsGSUYZEsuoePmjzsB3eFKSUEh3Gu1N3cqVUN",
                "xpub661MyMwAuDcm6CRQ5N4qiHKrJ39Xe1R1NyfouMKTTWcguwVcfrZJaNvhpebzGerh7gucBvzEQWRugZDuDXjNDRmXzSZe4c7mnTK97pTvGS8",
                "DMwo58pR1QLEFihHiXPVykYB6fJmsTeHvyTp7hRThAtCX8CvYzgPcn8XnmdfHGMQzT7ayAmfo4z3gY5KfbrZWZ6St24UVf2Qgo6oujFktLHdHY4",
                "DMwo58pR1QLEFihHiXPVykYB6fJmsTeHvyTp7hRThAtCX8CvYzgPcn8XnmdfHPmHJiEDXkTiJTVV9rHEBUem2mwVbbNfvT2MTcAqj3nesx8uBf9",
                "xprv9s21ZrQH143K24Mfq5zL5MhWK9hUhhGbd45hLXo2Pq2oqzMMo63oStZzF93Y5wvzdUayhgkkFoicQZcP3y52uPPxFnfoLZB21Teqt1VvEHx",
                "xprv9s21ZrQH143K24Mfq5zL5MhWK9hUhhGbd45hLXo2Pq2oqzMMo63oStZzFAzHGBP2UuGCqWLTAPLcMtD5SDKr24z3aiUvKr9bJpdrcLg1y3G",
                "xpub661MyMwAqRbcEYS8w7XLSVeEsBXy79zSzH1J8vCdxAZningWLdN3zgtU6Q5JXayek4PRsn35jii4veMimro1xefsM58PgBMrvdYre8QyULY",
                "xprv9s21ZrQH143K3QTDL4LXw2F7HEK3wJUD2nW2nRk4stbPy6cq3jPPqjiChkVvvNKmPGJxWUtg6LnF5kejMRNNU3TGtRBeJgk33yuGBxrMPHL",
            };

            foreach (var text in invalid)
            {
                if (text.StartsWith("xpub", StringComparison.Ordinal))
                {
                    Assert.Throws<FormatException>(() => ExtPubKey.Parse(text));
                }
                else
                {
                    Assert.Throws<FormatException>(() => ExtKey.Parse(text));
                }
            }
        }

        [Fact]
        public void Kaspa_prefixes_roundtrip_and_the_default_path_is_m_44h_111111h_0h()
        {
            using var master = ExtKey.CreateFromSeed(Encoders.Hex.DecodeData("000102030405060708090a0b0c0d0e0f"));
            var kprv = master.ToString(Network.Mainnet);
            var ktrv = master.ToString(Network.Testnet);
            Assert.StartsWith("kprv", kprv);
            Assert.StartsWith("ktrv", ktrv);
            Assert.Equal(111, kprv.Length);
            Assert.StartsWith("kpub", master.Neuter().ToString(Network.Mainnet));
            Assert.StartsWith("ktub", master.Neuter().ToString(Network.Testnet));
            Assert.StartsWith("ktub", master.Neuter().ToString(Network.Simnet));
            Assert.StartsWith("ktub", master.Neuter().ToString(Network.Devnet));
            Assert.Equal(HdKeyVersions.Kprv, Network.Mainnet.ExtPrivKeyVersion);
            Assert.Equal(HdKeyVersions.Ktub, Network.Devnet.ExtPubKeyVersion);

            using var parsed = ExtKey.Parse(kprv);
            Assert.Equal(master.PrivateKey.ToHex(), parsed.PrivateKey.ToHex());
            Assert.Equal(kprv, parsed.ToBase58());
            Assert.Equal(kprv, master.GetWif(Network.Mainnet));
            Assert.Equal(ktrv, master.GetWif(Network.Testnet));
            Assert.Equal(master.ToBase58(), master.ExportXprv());
            Assert.Equal(kprv, master.ExportXprv(Network.Mainnet));
            Assert.Equal(ktrv, master.ExportXprv(Network.Testnet));
            Assert.Equal("NKaspa.ExtKey", master.ToString());
            Assert.DoesNotContain(kprv, master.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("kprv", master.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("xprv", master.ToString(), StringComparison.Ordinal);

            Assert.Equal("m/44'/111111'/0'/0/1", KeyPath.KaspaReceive(1).ToString());
            Assert.Equal("m/44'/111111'/0'/1/0", KeyPath.KaspaChange(0).ToString());
            Assert.Equal(KeyPath.KaspaCoinType, 111111u);

            var mnemonic = new Mnemonic("abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon abandon about");
            using var hd = mnemonic.DeriveExtKey();
            using var receive = hd.Derive(KeyPath.KaspaReceive(0));
            var address = receive.PrivateKey.GetAddress(Network.Mainnet).ToString();
            Assert.StartsWith("kaspa:", address);
            Assert.True(KaspaAddress.IsValid(address));
            using var account = hd.Derive(KeyPath.KaspaAccount(0));
            var fromPublic = account.Neuter().Derive(new KeyPath("m/0/0"));
            Assert.Equal(address, fromPublic.GetAddress(Network.Mainnet).ToString());
        }

        [Fact]
        public void ExtPubKey_equality_includes_version_and_matches_the_operators()
        {
            using var master = ExtKey.CreateFromSeed(Encoders.Hex.DecodeData("000102030405060708090a0b0c0d0e0f"));
            using var account = master.Derive(KeyPath.KaspaAccount(0));
            var neutered = account.Neuter();
            var kpub = ExtPubKey.Parse(neutered.ToString(Network.Mainnet));
            var ktub = ExtPubKey.Parse(neutered.ToString(Network.Testnet));
            var kpubAgain = ExtPubKey.Parse(kpub.ToBase58());
            var simnet = ExtPubKey.Parse(neutered.ToString(Network.Simnet));
            var devnet = ExtPubKey.Parse(neutered.ToString(Network.Devnet));

            Assert.NotEqual(kpub.Version, ktub.Version);
            Assert.Equal(Network.Mainnet.ExtPubKeyVersion, kpub.Version);
            Assert.Equal(Network.Testnet.ExtPubKeyVersion, ktub.Version);
            Assert.Equal(ktub.Version, simnet.Version);
            Assert.Equal(ktub.Version, devnet.Version);

            Assert.True(kpub.Equals(kpubAgain));
            Assert.True(kpub.Equals((object)kpubAgain));
            Assert.True(kpub == kpubAgain);
            Assert.False(kpub != kpubAgain);
            Assert.Equal(kpub.GetHashCode(), kpubAgain.GetHashCode());

            Assert.False(kpub.Equals(ktub));
            Assert.False(kpub.Equals((object)ktub));
            Assert.False(kpub == ktub);
            Assert.True(kpub != ktub);
            Assert.NotEqual(kpub.GetHashCode(), ktub.GetHashCode());
            Assert.Equal(2, new HashSet<ExtPubKey> { kpub, ktub }.Count);

            Assert.True(ktub.Equals(simnet));
            Assert.True(ktub == devnet);
            Assert.True((ExtPubKey?)null == null);
            Assert.False(kpub == null);
            Assert.False(null == kpub);
            Assert.True(kpub != null);
            Assert.False(kpub.Equals(null));
        }

        private static void AssertChain(string seedHex, params string[] rows)
        {
            using var master = ExtKey.CreateFromSeed(Encoders.Hex.DecodeData(seedHex));
            for (var i = 0; i < rows.Length; i += 3)
            {
                var path = rows[i];
                var xpub = rows[i + 1];
                var xprv = rows[i + 2];
                var node = path == "m" ? master : master.Derive(new KeyPath(path));
                try
                {
                    Assert.Equal(xprv, node.ToBase58(HdKeyVersions.Xprv));
                    Assert.Equal(xpub, node.Neuter().ToBase58(HdKeyVersions.Xpub));
                    using var parsed = ExtKey.Parse(xprv);
                    Assert.Equal(xpub, parsed.Neuter().ToBase58());
                }
                finally
                {
                    if (!ReferenceEquals(node, master))
                    {
                        node.Dispose();
                    }
                }
            }
        }

        [Fact]
        public void Span_path_matches_the_string_path()
        {
            var chars = "m/44'/111111'/0'/0/0".ToCharArray();
            var fromSpan = new KeyPath(chars.AsSpan());
            var fromString = new KeyPath(new string(chars));
            Assert.Equal(fromString.ToString(), fromSpan.ToString());
            Array.Clear(chars, 0, chars.Length);
        }

        private static byte[] Bytes(string text)
        {
            return System.Text.Encoding.ASCII.GetBytes(text);
        }

        private static string Hex(byte[] data)
        {
            return Encoders.Hex.EncodeData(data);
        }
    }
}
