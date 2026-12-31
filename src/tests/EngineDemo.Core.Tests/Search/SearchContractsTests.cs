using EngineDemo.Core.Board;
using EngineDemo.Core.Search;

namespace EngineDemo.Core.Tests.Search;

/// <summary>Tests immutable Core search inputs and result contracts.</summary>
public sealed class SearchContractsTests
{
    [Fact]
    public void SearchLimits_DepthIsValidatedAndImmutable()
    {
        var limits = SearchLimits.ForDepth(8);

        Assert.Equal(SearchLimitType.Depth, limits.Type);
        Assert.Equal(8, limits.Depth);
        Assert.Null(limits.MoveTime);
        Assert.False(limits.IsInfinite);
        Assert.Throws<ArgumentOutOfRangeException>(() => SearchLimits.ForDepth(0));
    }

    [Fact]
    public void SearchLimits_MoveTimeIsValidatedAndImmutable()
    {
        var limits = SearchLimits.ForMoveTime(TimeSpan.FromMilliseconds(250));

        Assert.Equal(SearchLimitType.MoveTime, limits.Type);
        Assert.Equal(TimeSpan.FromMilliseconds(250), limits.MoveTime);
        Assert.Null(limits.Depth);
        Assert.False(limits.IsInfinite);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SearchLimits.ForMoveTime(TimeSpan.Zero));
    }

    [Fact]
    public void SearchLimits_InfiniteHasNoFiniteLimit()
    {
        var limits = SearchLimits.Infinite();

        Assert.Equal(SearchLimitType.Infinite, limits.Type);
        Assert.True(limits.IsInfinite);
        Assert.Null(limits.Depth);
        Assert.Null(limits.MoveTime);
    }

    [Fact]
    public void SearchResult_TerminalPositionHasExplicitNoMoveResult()
    {
        var result = SearchResult.NoMove(
            score: 0,
            completedDepth: 0,
            nodes: 1,
            elapsed: TimeSpan.FromMilliseconds(5));

        Assert.Null(result.BestMove);
        Assert.Empty(result.PrincipalVariation);
        Assert.Equal(0, result.Score);
        Assert.Equal(0, result.CompletedDepth);
        Assert.Equal(1, result.Nodes);
        Assert.Equal(TimeSpan.FromMilliseconds(5), result.Elapsed);
    }

    [Fact]
    public void SearchResult_PrincipalVariationIsReadOnlyAndContainsNoProtocolText()
    {
        var move = new Move(
            new Square(12),
            new Square(28),
            promotion: null,
            flags: MoveFlags.DoublePawnPush);
        var pv = new[] { move };

        var result = new SearchResult(
            move,
            score: 25,
            completedDepth: 4,
            principalVariation: pv,
            nodes: 100,
            elapsed: TimeSpan.FromMilliseconds(12));

        Assert.Equal(move, result.BestMove);
        Assert.Equal(pv, result.PrincipalVariation);
        Assert.Equal(25, result.Score);
        Assert.Equal(4, result.CompletedDepth);
    }
}
