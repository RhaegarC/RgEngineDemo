using EngineDemo.Core.Board;
using EngineDemo.Core.Notation;

namespace EngineDemo.Core.Tests.Board;

public sealed class PerftTests
{
    [Theory]
    [InlineData(1, 20)]
    [InlineData(2, 400)]
    [InlineData(3, 8902)]
    [InlineData(4, 197281)]
    public void Perft_InitialPosition(int depth, ulong expected)
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        Assert.Equal(expected, Perft.Count(position, depth));
    }

    [Theory]
    [InlineData(1, 45)]
    [InlineData(2, 1947)]
    [InlineData(3, 85877)]
    public void Perft_Kiwipete(int depth, ulong expected)
    {
        var position = FenParser.Parse(
            "r3k2r/p1ppqpb1/bn2pnp1/2pP4/1p2P3/2N2N2/PPQBBPPP/R3K2R w KQkq - 0 1");

        Assert.Equal(expected, Perft.Count(position, depth));
    }

    [Fact]
    public void Divide_ReportsDeterministicRootCounts()
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        var divide = Perft.Divide(position, 2);

        Assert.Equal(20, divide.Count);
        Assert.Equal(400UL, divide.Values.Aggregate(0UL, (sum, entry) => sum + entry.Nodes));
    }
}
