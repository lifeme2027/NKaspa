using NKaspa.Policy;
using Xunit;

namespace NKaspa.Tests
{
    /// <summary>
    /// One case for each <see cref="KaspaTransactionBuilderReason"/>.
    /// Amounts are local. The hex keys are the same public test scalars as the builder tests.
    /// </summary>
    public class TransactionBuilderExceptionTests
    {
        private const string SecretA = "0000000000000000000000000000000000000000000000000000000000000003";
        private const string SecretB = "B7E151628AED2A6ABF7158809CF4F3C762E7160F38B4DA56A784D9045190CFEF";

        [Fact]
        public void Insufficient_funds_reports_needed_and_available()
        {
            using var payer = Key.Parse(SecretA);
            var coin = CoinOf(payer, 1000, 4, 0);
            var poor = new TransactionBuilder()
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payer.GetAddress(Network.Mainnet), new Money(5000))
                .SendFees(new Money(100));

            KaspaTransactionBuilderException? caught = null;
            try
            {
                poor.BuildTransaction(true);
            }
            catch (InvalidOperationException error)
            {
                caught = Assert.IsType<KaspaTransactionBuilderException>(error);
            }

            Assert.NotNull(caught);
            Assert.Equal(KaspaTransactionBuilderReason.InsufficientFunds, caught.Reason);
            Assert.Equal("Not enough funds.", caught.Message);
            Assert.Equal(5100UL, caught.Needed);
            Assert.Equal(1000UL, caught.Available);
            Assert.Equal(0UL, poor.ChangeFoldedIntoFee.Sompi);

            var shortfall = AssertBuilder(() => new DefaultCoinSelector().Select(new[] { coin }, new Money(80_000_000)));
            Assert.Equal(KaspaTransactionBuilderReason.InsufficientFunds, shortfall.Reason);
            Assert.Equal(80_000_000UL, shortfall.Needed);
            Assert.Equal(1000UL, shortfall.Available);

            var left = CoinOf(payer, (ulong.MaxValue / 2) + 1, 5, 0);
            var right = CoinOf(payer, (ulong.MaxValue / 2) + 1, 6, 0);
            var overflow = AssertBuilder(() => new DefaultCoinSelector().Select(new[] { left, right }, new Money(left.Amount.Sompi + 1)));
            Assert.Equal(KaspaTransactionBuilderReason.InsufficientFunds, overflow.Reason);
            Assert.Equal(left.Amount.Sompi + 1, overflow.Needed);
            Assert.Null(overflow.Available);
        }

        [Fact]
        public void Mass_above_the_cap_reports_mass_and_cap()
        {
            using var payer = Key.Parse(SecretA);
            var coin = CoinOf(payer, 100_000_000, 9, 0);
            var before = new TransactionBuilder(Network.Mainnet, toccataActive: false)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payer.GetAddress(Network.Mainnet), new Money(4_761_904))
                .SendFees(new Money(95_238_096));
            var error = AssertBuilder(() => before.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
            Assert.Equal("Transaction mass exceeds the standard maximum.", error.Message);
            Assert.Equal(100_000UL, error.Cap);
            Assert.True(error.Mass > error.Cap);
            Assert.Null(error.Needed);
            Assert.Null(error.Change);

            var after = new TransactionBuilder()
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payer.GetAddress(Network.Mainnet), new Money(4_761_904))
                .SendFees(new Money(95_238_096));
            var tx = after.BuildTransaction(true);
            var mass = MassCalculator.Calculate(tx, new[] { coin.Utxo }, before.MassLimits);
            Assert.Equal(mass.FeeMass, error.Mass);
        }

        [Fact]
        public void Unfoldable_change_reports_the_fold_cap()
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            const ulong input = 5_000_000_000UL;
            const ulong send = 10_000_000UL;
            var coin = CoinOf(payer, input, 24, 0);
            var builder = new TransactionBuilder(Network.Mainnet, toccataActive: false)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Mainnet), new Money(send))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendEstimatedFees(new FeeRate(150));
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            var cap = builder.MinimumChange.Sompi > builder.MaxFoldedChange.Sompi
                ? builder.MinimumChange.Sompi
                : builder.MaxFoldedChange.Sompi;
            Assert.Equal(KaspaTransactionBuilderReason.ChangeUnfoldable, error.Reason);
            Assert.Equal(
                "Change would exceed the mass limit. Folding it into the fee would burn more than MaxFoldedChange allows. Split the send or add inputs so the change output fits.",
                error.Message);
            Assert.Equal(cap, error.MaxFoldedChange);
            Assert.Equal(10_000_000UL, error.MaxFoldedChange);
            Assert.True(error.Change > error.MaxFoldedChange);
            Assert.Null(error.Mass);
            Assert.Equal(0UL, builder.ChangeFoldedIntoFee.Sompi);
        }

        [Fact]
        public void Fee_below_the_relay_floor_reports_fee_and_minimum()
        {
            using var payer = Key.Parse(SecretA);
            var coin = CoinOf(payer, 100_000_000, 10, 0);
            var builder = new TransactionBuilder()
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payer.GetAddress(Network.Mainnet), new Money(50_000_000))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendFees(new Money(1));
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.FeeBelowMinimum, error.Reason);
            Assert.Equal("Fee is below the minimum relay rate of 100 sompi per gram.", error.Message);
            Assert.Equal(1UL, error.Fee);
            Assert.True(error.MinimumFee > error.Fee);

            builder.AllowBelowMinimumRelayFee = true;
            var tx = builder.BuildTransaction(true);
            var mass = MassCalculator.Calculate(tx, new[] { coin.Utxo });
            Assert.Equal(MassCalculator.RelayMass(mass) * builder.MinimumRelayFeeRate, error.MinimumFee);
            Assert.Equal(203_600UL, error.MinimumFee);
        }

        [Fact]
        public void Missing_key_reports_the_input_index()
        {
            using var payer = Key.Parse(SecretA);
            var coin = CoinOf(payer, 100_000_000, 5, 0);
            var builder = new TransactionBuilder()
                .AddCoins(coin)
                .Send(payer.GetAddress(Network.Mainnet), new Money(40_000_000))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendFees(new Money(1_000_000));
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.NoMatchingKey, error.Reason);
            Assert.Equal("No private key matches an input script.", error.Message);
            Assert.Equal(0, error.InputIndex);
            Assert.Null(error.Outpoint);
        }

        [Fact]
        public void Unknown_must_spend_reports_the_outpoint()
        {
            using var payer = Key.Parse(SecretA);
            var coin = CoinOf(payer, 100_000_000, 50, 0);
            var missing = new OutPoint(new uint256(99), 7);
            var builder = new TransactionBuilder()
                .AddKeys(payer)
                .AddCoins(coin)
                .MustSpend(missing)
                .Send(payer.GetAddress(Network.Mainnet), new Money(1_000_000))
                .SendFees(new Money(1_000_000));
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.MustSpendUnknown, error.Reason);
            Assert.Equal("A must-spend outpoint was not added with AddCoins.", error.Message);
            Assert.Equal(missing, error.Outpoint);
            Assert.Null(error.InputIndex);
        }

        [Fact]
        public void No_outputs_reports_that_reason()
        {
            var error = AssertBuilder(() => new TransactionBuilder().SendFees(new Money(1)).BuildTransaction(false));
            Assert.Equal(KaspaTransactionBuilderReason.NoOutputs, error.Reason);
            Assert.Equal("No outputs to send.", error.Message);
            Assert.Null(error.Needed);
            Assert.Null(error.Fee);
        }

        [Fact]
        public void Fee_estimate_that_does_not_settle_reports_that_reason()
        {
            using var payer = Key.Parse(SecretA);
            const ulong send = 1_000_000_000_000UL;
            const ulong surplus = 20_000_000UL;
            var builder = new TransactionBuilder
            {
                MinimumChange = Money.Zero,
            };
            builder.AddKeys(payer)
                .AddCoins(CoinOf(payer, send + surplus, 30, 0))
                .Send(payer.GetAddress(Network.Mainnet), new Money(send))
                .SetChange(payer.GetAddress(Network.Mainnet))
                .SendEstimatedFees(FeeRate.MinimumRelay);
            var error = AssertBuilder(() => builder.BuildTransaction(false));
            Assert.Equal(KaspaTransactionBuilderReason.FeeEstimateDidNotConverge, error.Reason);
            Assert.Equal("Fee estimate did not converge.", error.Message);
            Assert.Null(error.Needed);
            Assert.Null(error.Mass);
            Assert.Equal(0UL, builder.ChangeFoldedIntoFee.Sompi);
        }

        [Fact]
        public void Unknown_built_input_reports_the_outpoint()
        {
            var outpoint = new OutPoint(new uint256(4), 1);
            var error = KaspaTransactionBuilderException.UnknownInput(outpoint);
            Assert.IsAssignableFrom<InvalidOperationException>(error);
            Assert.Equal(KaspaTransactionBuilderReason.UnknownInput, error.Reason);
            Assert.Equal("Built input is not a known coin.", error.Message);
            Assert.Equal(outpoint, error.Outpoint);
            Assert.Null(error.Needed);
            Assert.Throws<ArgumentNullException>(() => KaspaTransactionBuilderException.UnknownInput(null!));
        }

        [Fact]
        public void Missing_change_script_reports_the_change()
        {
            using var payer = Key.Parse(SecretA);
            var builder = new TransactionBuilder()
                .AddKeys(payer)
                .AddCoins(CoinOf(payer, 100_000_000, 11, 0))
                .Send(payer.GetAddress(Network.Mainnet), new Money(40_000_000))
                .SendFees(new Money(1_000_000));
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.ChangeScriptMissing, error.Reason);
            Assert.Equal("Change is due and no change script was set.", error.Message);
            Assert.Equal(59_000_000UL, error.Change);
            Assert.Null(error.MaxFoldedChange);
        }

        [Fact]
        public void Two_fee_modes_report_the_conflict()
        {
            using var payer = Key.Parse(SecretA);
            var builder = new TransactionBuilder()
                .Send(payer.GetAddress(Network.Mainnet), new Money(1000))
                .SendFees(new Money(1000))
                .SendEstimatedFees(FeeRate.MinimumRelay);
            var error = AssertBuilder(() => builder.BuildTransaction(false));
            Assert.Equal(KaspaTransactionBuilderReason.ConflictingFeeModes, error.Reason);
            Assert.Equal("Set only one of SendFees, SendEstimatedFees, or SendMinimumRelayFee.", error.Message);
            Assert.Null(error.Fee);
        }

        [Fact]
        public void Missing_fee_mode_reports_that_reason()
        {
            using var payer = Key.Parse(SecretA);
            var builder = new TransactionBuilder()
                .AddCoins(CoinOf(payer, 100_000_000, 12, 0))
                .Send(payer.GetAddress(Network.Mainnet), new Money(1000));
            var error = AssertBuilder(() => builder.BuildTransaction(false));
            Assert.Equal(KaspaTransactionBuilderReason.FeeModeMissing, error.Reason);
            Assert.Equal("Set SendFees, SendEstimatedFees, or SendMinimumRelayFee.", error.Message);
            Assert.Null(error.Fee);
            Assert.Null(error.Needed);
        }

        [Theory]
        [InlineData(1_000_000UL, 990_000UL, 1_000_000UL)]
        [InlineData(1_900_000UL, 516_315UL, 526_315UL)]
        public void Small_payment_reports_storage_mass_on_the_payment_output(ulong pay, ulong paymentOnlyStorage, ulong paymentTerm)
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            var builder = new TransactionBuilder(Network.Testnet)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Testnet), new Money(pay))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
            Assert.Equal(paymentOnlyStorage, error.Mass);
            Assert.Equal(500_000UL, error.Cap);
            Assert.Null(error.Change);
            Assert.Contains("KIP-9 storage mass", error.Message, StringComparison.Ordinal);
            Assert.Contains("without a change output", error.Message, StringComparison.Ordinal);
            Assert.Contains("Output 0 (" + pay.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sompi)", error.Message, StringComparison.Ordinal);
            Assert.Contains(paymentTerm.ToString(System.Globalization.CultureInfo.InvariantCulture), error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("Change would exceed the mass limit", error.Message, StringComparison.Ordinal);
            Assert.Equal(paymentOnlyStorage, MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { pay }));
        }

        [Fact]
        public void Payment_just_under_the_storage_cap_with_change_stays_change_unfoldable()
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            const decimal kas = 0.02m;
            var pay = Money.Coins(kas).Sompi;
            var builder = new TransactionBuilder(Network.Testnet)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Testnet), new Money(pay))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.ChangeUnfoldable, error.Reason);
            Assert.Equal(
                "Change would exceed the mass limit. Folding it into the fee would burn more than MaxFoldedChange allows. Split the send or add inputs so the change output fits.",
                error.Message);
            Assert.True(error.Change > error.MaxFoldedChange);
            Assert.Null(error.Mass);
            Assert.Equal(490_000UL, MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { pay }));
        }

        [Fact]
        public void Payment_just_above_the_storage_threshold_builds()
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            var coin = CoinOf(payer, 100_000_000, 918, 0);
            var builder = new TransactionBuilder(Network.Testnet)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Testnet), Money.Coins(0.021m))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var tx = builder.BuildTransaction(true);
            Assert.Equal(476_425UL, MassCalculator.Calculate(tx, new[] { coin.Utxo }).StorageMass);
        }

        [Theory]
        [InlineData(1_960_780UL, true, 500_001UL)]
        [InlineData(1_960_781UL, false, 500_000UL)]
        public void Toccata_storage_boundary_is_strictly_above_the_cap(ulong pay, bool massExceeded, ulong paymentOnlyStorage)
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            var builder = new TransactionBuilder(Network.Testnet)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Testnet), new Money(pay))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(paymentOnlyStorage, MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { pay }));
            if (massExceeded)
            {
                Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
                Assert.Equal(paymentOnlyStorage, error.Mass);
                Assert.Equal(500_000UL, error.Cap);
                Assert.Contains("Output 0 (" + pay.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sompi)", error.Message, StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal(KaspaTransactionBuilderReason.ChangeUnfoldable, error.Reason);
                Assert.Null(error.Mass);
            }
        }

        [Fact]
        public void Pre_toccata_small_payment_reports_mass_exceeded_against_the_per_tx_cap()
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            var pay = Money.Coins(0.05m).Sompi;
            var builder = new TransactionBuilder(Network.Testnet, toccataActive: false)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Testnet), new Money(pay))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            Assert.Equal(100_000UL, builder.MaximumMass);
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            var paymentOnlyStorage = MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { pay });
            Assert.Equal(190_000UL, paymentOnlyStorage);
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
            Assert.Equal(paymentOnlyStorage, error.Mass);
            Assert.Equal(100_000UL, error.Cap);
            Assert.Null(error.Change);
            Assert.Contains("Output 0 (" + pay.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sompi)", error.Message, StringComparison.Ordinal);
            Assert.Contains("exceeds the 100000 mass limit for this transaction", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("storage-mass limit", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("Change would exceed the mass limit", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Maximum_mass_above_the_storage_cap_leaves_the_payment_cap_at_500000()
        {
            using var payer = Key.Parse(SecretA);
            using var payee = Key.Parse(SecretB);
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            var pay = 1_900_000UL;
            var builder = new TransactionBuilder(Network.Testnet)
            {
                MaximumMass = 900_000UL,
            }
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payee.GetAddress(Network.Testnet), new Money(pay))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var paymentOnlyStorage = MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { pay });
            Assert.InRange(paymentOnlyStorage, 500_001UL, 900_000UL);
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
            Assert.Equal(paymentOnlyStorage, error.Mass);
            Assert.Equal(500_000UL, error.Cap);
        }

        [Fact]
        public void Multiple_payment_outputs_sum_storage_and_the_message_names_the_dominant_output()
        {
            using var payer = Key.Parse(SecretA);
            using var payeeA = Key.Parse(SecretB);
            using var payeeB = Key.Create();
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            var small = Money.Coins(0.02m).Sompi;
            var large = Money.Coins(0.5m).Sompi;
            var builder = new TransactionBuilder(Network.Testnet)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payeeA.GetAddress(Network.Testnet), new Money(small))
                .Send(payeeB.GetAddress(Network.Testnet), new Money(large))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            var paymentOnlyStorage = MassCalculator.StorageMass(
                new ulong[] { coin.Amount.Sompi },
                new ulong[] { small, large });
            Assert.True(paymentOnlyStorage > 500_000UL);
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
            Assert.Equal(paymentOnlyStorage, error.Mass);
            Assert.Equal(500_000UL, error.Cap);
            // The smaller output has the larger KIP-9 term (10^12 / amount) and must be named.
            Assert.Contains("Output 0 (" + small.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sompi)", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("Output 1 (" + large.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sompi)", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Equal_payment_outputs_exceed_the_cap_only_when_their_storage_is_summed()
        {
            using var payer = Key.Parse(SecretA);
            using var payeeA = Key.Parse(SecretB);
            using var payeeB = Key.Create();
            var coin = CoinOf(payer, 100_000_000, 908, 0);
            var each = Money.Coins(0.03m).Sompi;
            var oneTermStorage = MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { each });
            var bothStorage = MassCalculator.StorageMass(new ulong[] { coin.Amount.Sompi }, new ulong[] { each, each });
            Assert.True(oneTermStorage <= 500_000UL);
            Assert.True(bothStorage > 500_000UL);
            var builder = new TransactionBuilder(Network.Testnet)
                .AddKeys(payer)
                .AddCoins(coin)
                .Send(payeeA.GetAddress(Network.Testnet), new Money(each))
                .Send(payeeB.GetAddress(Network.Testnet), new Money(each))
                .SetChange(payer.GetAddress(Network.Testnet))
                .SendMinimumRelayFee();
            var error = AssertBuilder(() => builder.BuildTransaction(true));
            Assert.Equal(KaspaTransactionBuilderReason.MassExceeded, error.Reason);
            Assert.Equal(bothStorage, error.Mass);
            Assert.Equal(500_000UL, error.Cap);
        }

        private static KaspaTransactionBuilderException AssertBuilder(Action build)
        {
            var error = Assert.Throws<KaspaTransactionBuilderException>(build);
            Assert.IsAssignableFrom<InvalidOperationException>(error);
            return error;
        }

        private static Coin CoinOf(Key key, ulong amount, ulong txId, uint index)
        {
            return new Coin(new OutPoint(new uint256(txId), index), new UtxoEntry(amount, key.PubKey.GetScriptPubKey(), 1, false));
        }
    }
}
