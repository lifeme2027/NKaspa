namespace NKaspa.Samples.AspNetCheckout.Addresses;

/// <summary>
/// Derives receive addresses <c>account/0/i</c> from an account-level ktub.
/// Parses the key once. Public derivation only.
/// </summary>
public sealed class AddressDeriver
{
    private readonly ExtPubKey _receiveChain;

    /// <exception cref="InvalidOperationException">The key is not a usable testnet account public key.</exception>
    public AddressDeriver(string ktub)
    {
        KeyGuard.EnsureTestnetAccountKey(ktub);
        var text = ktub.Trim();
        ExtPubKey account;
        try
        {
            // Requires the testnet public version (ktub); a kpub or Bitcoin version throws FormatException.
            account = ExtPubKey.Parse(text, Network.Testnet);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            throw new InvalidOperationException("Checkout:Ktub is not a valid testnet extended public key (ktub). " + ex.Message, ex);
        }

        _receiveChain = account.Derive(0);
    }

    /// <summary>Address for receive index <paramref name="index"/> on testnet.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is hardened (≥ 0x80000000).</exception>
    public string Derive(uint index)
    {
        if (index > AddressDeriverLimits.MaxIndex)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "Hardened indexes cannot be derived from a public key.");
        }

        return _receiveChain.Derive(index).GetAddress(Network.Testnet).ToString();
    }
}
