using NKaspa.DataEncoders;
using Xunit;

namespace NKaspa.Tests
{
    public class ExtPubKeyNetworkTests
    {
        // Public account keys only (same key, two versions). Made from discarded random entropy.
        private const string Ktub = "ktub23ATyNPJw3DLg8b9KayCqZvPkYc5VfzkdGfYPvChH9w4MGwZxKEm4Y3HDxbEFqjdcWAGtTFUrd5w5BB6ck8osqsfuksSiSx8xDBA5kHpRBx";
        private const string Kpub = "kpub2JUYHdXdy4VRW5NHVpnKWp7SVtirbRFik2NosktP7Mn5eyvAHUK7VKBFSXVEAtN9miXovgJtqXw1N6gY6QeAQohJuMRj29ejNTzbUsBMaV9";

        [Fact]
        public void Kpub_on_mainnet_parses()
        {
            var key = ExtPubKey.Parse(Kpub, Network.Mainnet);
            Assert.Equal(Network.Mainnet, key.Network);
            Assert.Equal(Kpub, key.ToString());
        }

        [Fact]
        public void Ktub_on_testnet_parses()
        {
            var key = ExtPubKey.Parse(Ktub, Network.Testnet);
            Assert.Equal(Network.Testnet, key.Network);
            Assert.Equal(Ktub, key.ToString());
        }

        [Fact]
        public void Kpub_on_testnet_throws_with_both_networks_named()
        {
            var ex = Assert.Throws<FormatException>(() => ExtPubKey.Parse(Kpub, Network.Testnet));
            Assert.Contains("expected testnet (ktub)", ex.Message);
            Assert.Contains("actual mainnet (kpub)", ex.Message);
        }

        [Fact]
        public void Ktub_on_mainnet_throws_with_both_networks_named()
        {
            var ex = Assert.Throws<FormatException>(() => ExtPubKey.Parse(Ktub, Network.Mainnet));
            Assert.Contains("expected mainnet (kpub)", ex.Message);
            Assert.Contains("actual testnet/simnet/devnet (ktub)", ex.Message);
        }

        [Fact]
        public void Ktub_is_accepted_on_simnet_and_devnet()
        {
            Assert.Equal(Ktub, ExtPubKey.Parse(Ktub, Network.Simnet).ToString());
            Assert.Equal(Ktub, ExtPubKey.Parse(Ktub, Network.Devnet).ToString());
        }

        [Fact]
        public void Bitcoin_public_prefixes_are_rejected_and_have_no_network()
        {
            var plain = ExtPubKey.Parse(Ktub);
            foreach (var version in new[] { HdKeyVersions.Xpub, HdKeyVersions.Tpub })
            {
                var text = plain.ToBase58(version);
                Assert.Null(ExtPubKey.Parse(text).Network);
                var ex = Assert.Throws<FormatException>(() => ExtPubKey.Parse(text, Network.Mainnet));
                Assert.Contains("actual non-Kaspa", ex.Message);
                Assert.False(ExtPubKey.TryParse(text, Network.Testnet, out _));
            }
        }

        [Fact]
        public void Private_version_prefix_is_rejected()
        {
            // Swap only the 4 version bytes of a public payload to the testnet private version.
            var payload = Base58CheckEncoder.Decode(Ktub);
            payload[0] = 0x03; payload[1] = 0x90; payload[2] = 0x9E; payload[3] = 0x07;
            var text = Base58CheckEncoder.Encode(payload);
            Assert.Throws<FormatException>(() => ExtPubKey.Parse(text, Network.Testnet));
            Assert.False(ExtPubKey.TryParse(text, Network.Testnet, out _));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-key")]
        [InlineData("ktub")]
        public void Garbage_is_rejected(string text)
        {
            Assert.ThrowsAny<Exception>(() => ExtPubKey.Parse(text, Network.Testnet));
            Assert.False(ExtPubKey.TryParse(text, Network.Testnet, out var result));
            Assert.Null(result);
        }

        [Fact]
        public void TryParse_covers_the_four_combinations()
        {
            Assert.True(ExtPubKey.TryParse(Kpub, Network.Mainnet, out var a));
            Assert.Equal(Network.Mainnet, a!.Network);
            Assert.True(ExtPubKey.TryParse(Ktub, Network.Testnet, out var b));
            Assert.Equal(Network.Testnet, b!.Network);
            Assert.False(ExtPubKey.TryParse(Kpub, Network.Testnet, out var c));
            Assert.Null(c);
            Assert.False(ExtPubKey.TryParse(Ktub, Network.Mainnet, out var d));
            Assert.Null(d);
            Assert.False(ExtPubKey.TryParse(null, Network.Testnet, out _));
        }

        [Fact]
        public void Null_arguments_throw()
        {
            Assert.Throws<ArgumentNullException>(() => ExtPubKey.Parse(Ktub, null!));
            Assert.Throws<ArgumentNullException>(() => ExtPubKey.Parse(null!, Network.Testnet));
            Assert.Throws<ArgumentNullException>(() => ExtPubKey.TryParse(Ktub, null!, out _));
        }

        [Fact]
        public void Parse_without_network_is_unchanged()
        {
            Assert.Equal(Kpub, ExtPubKey.Parse(Kpub).ToString());
            Assert.Equal(Ktub, ExtPubKey.Parse(Ktub).ToString());
        }

        [Fact]
        public void Parse_without_network_kpub_and_ktub_of_the_same_key_are_not_equal()
        {
            // 6bd5b83 still compared key material only and asserted these were Equal.
            // Equality now includes Version, so a kpub and a ktub of the same key differ.
            Assert.NotEqual(ExtPubKey.Parse(Kpub), ExtPubKey.Parse(Ktub));
        }
    }
}