namespace NKaspa
{
    /// <summary>
    /// Fee rate in sompi per gram. Kaspa counterpart of NBitcoin.FeeRate.
    /// A gram is one unit of normalized transaction mass, not a kilobyte.
    /// The minimum relay fee is 100 sompi times the larger of compute mass and normalized transient mass.
    /// Storage mass is not part of that floor. <see cref="Policy.MassCalculator.MinimumRelayFee(Policy.TransactionMass)"/> applies it.
    /// A standard one-input Schnorr payment with change has compute mass 2036 grams, so the floor is 203600 sompi, about 0.002 KAS.
    /// That is not the payment's full mass. Fee mass also includes normalized KIP-9 storage mass, which small outputs raise,
    /// and nodes order, select, and evict transactions by fee divided by fee mass.
    /// Paying 0.2 KAS from a 1 KAS input has storage mass of about 52500-53400 grams depending on the fee (52531 at the floor, 53393 at the larger estimated fee), so <c>SendEstimatedFees(FeeRate.MinimumRelay)</c> pays 5339300 sompi,
    /// while <c>SendMinimumRelayFee()</c> pays 203600. Using <see cref="MinimumRelay"/> with <c>SendEstimatedFees</c> is not the same as <c>SendMinimumRelayFee</c>.
    /// <see cref="GetFee"/> multiplies this rate by a gram count. It does not itself reject a rate below the relay floor.
    /// </summary>
    public readonly struct FeeRate : IEquatable<FeeRate>
    {
        /// <summary>Minimum relay rate, 100 sompi per gram.</summary>
        public const ulong MinimumRelaySompiPerGram = 100;

        /// <summary>Creates a rate. Values below <see cref="MinimumRelaySompiPerGram"/> are representable.</summary>
        public FeeRate(ulong sompiPerGram)
        {
            SompiPerGram = sompiPerGram;
        }

        /// <summary>Sompi charged for one gram of mass.</summary>
        public ulong SompiPerGram { get; }

        /// <summary>100 sompi per gram.</summary>
        public static FeeRate MinimumRelay
        {
            get { return new FeeRate(MinimumRelaySompiPerGram); }
        }

        /// <summary>
        /// Fee for <paramref name="mass"/> grams at this rate. The product must fit in 64 bits.
        /// Pass compute mass, normalized transient mass, or <see cref="Policy.TransactionMass.FeeMass"/>, whichever the quote is for.
        /// <see cref="Policy.MassCalculator.EstimateFee(FeeRate, ulong)"/> is the same product and rejects a rate below 100 sompi per gram.
        /// </summary>
        public Money GetFee(ulong mass)
        {
            return new Money(checked(SompiPerGram * mass));
        }

        /// <inheritdoc />
        public bool Equals(FeeRate other)
        {
            return SompiPerGram == other.SompiPerGram;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is FeeRate other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return SompiPerGram.GetHashCode();
        }

        /// <summary>The rate as a decimal number of sompi per gram.</summary>
        public override string ToString()
        {
            return SompiPerGram.ToString(System.Globalization.CultureInfo.InvariantCulture) + " sompi/g";
        }
    }
}
