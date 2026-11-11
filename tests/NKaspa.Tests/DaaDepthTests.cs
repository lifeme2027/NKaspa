using Xunit;

namespace NKaspa.Tests
{
    /// <summary>
    /// DAA-score depth on <see cref="UtxoEntry"/> and <see cref="Coin"/>.
    /// Depth is virtual DAA minus <see cref="UtxoEntry.BlockDaaScore"/>, clamped at 0, with no "+1".
    /// </summary>
    public class DaaDepthTests
    {
        [Fact]
        public void Depth_is_the_daa_delta_and_clamps_at_zero()
        {
            using var key = Key.Create();
            var entry = new UtxoEntry(Money.Coins(1m), key.PubKey.GetScriptPubKey(), 5000, false);
            Assert.Equal(1000UL, entry.GetDaaDepth(6000));
            Assert.Equal(0UL, entry.GetDaaDepth(5000));
            Assert.Equal(0UL, entry.GetDaaDepth(4999));
            Assert.Equal(0UL, entry.GetDaaDepth(0));

            var coin = new Coin(new OutPoint(new uint256(1), 0), entry);
            Assert.Equal(1000UL, coin.GetDaaDepth(6000));
            Assert.Equal(0UL, coin.GetDaaDepth(5000));
            Assert.Equal(0UL, coin.GetDaaDepth(4999));
            Assert.Equal(0UL, coin.GetDaaDepth(0));
            Assert.Equal(entry.GetDaaDepth(4999), coin.GetDaaDepth(4999));
            Assert.Equal(entry.GetDaaDepth(6000), coin.GetDaaDepth(6000));
        }

        [Fact]
        public void The_helper_is_named_get_daa_depth_not_confirmations()
        {
            Assert.NotNull(typeof(UtxoEntry).GetMethod(nameof(UtxoEntry.GetDaaDepth)));
            Assert.NotNull(typeof(Coin).GetMethod(nameof(Coin.GetDaaDepth)));
            Assert.Null(typeof(UtxoEntry).GetProperty("Confirmations"));
            Assert.Null(typeof(Coin).GetProperty("Confirmations"));
        }
    }
}
