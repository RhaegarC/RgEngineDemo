using System.Threading;
using EngineDemo.Core.Board;
using EngineDemo.Core.Search;

namespace EngineDemo.Core.Tests.Search;

public sealed class IterativeDeepeningSearchTests
{
    [Fact]
    public void Search_CheckmateRootReturnsNoMove()
    {
        var position = FenParser.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");

        var result = IterativeDeepeningSearch.Search(
            position,
            SearchLimits.ForDepth(4),
            CancellationToken.None);

        Assert.Null(result.BestMove);
        Assert.Empty(result.PrincipalVariation);
        Assert.Equal(0, result.CompletedDepth);
    }

    [Fact]
    public void Search_StalemateRootReturnsNoMove()
    {
        var position = FenParser.Parse("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");

        var result = IterativeDeepeningSearch.Search(
            position,
            SearchLimits.ForDepth(4),
            CancellationToken.None);

        Assert.Null(result.BestMove);
        Assert.Empty(result.PrincipalVariation);
        Assert.Equal(0, result.CompletedDepth);
    }

    [Fact]
    public void Search_DepthProgressionIsDeterministic()
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        var first = IterativeDeepeningSearch.Search(
            position,
            SearchLimits.ForDepth(3),
            CancellationToken.None);
        var second = IterativeDeepeningSearch.Search(
            position,
            SearchLimits.ForDepth(3),
            CancellationToken.None);

        Assert.Equal(3, first.CompletedDepth);
        Assert.Equal(first.BestMove, second.BestMove);
        Assert.Equal(first.Score, second.Score);
        Assert.Equal(first.PrincipalVariation, second.PrincipalVariation);
    }

    [Fact]
    public void Search_DepthExceedingMaximumPlyIsExplicit()
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        Assert.Throws<MaximumPlyExceededException>(() =>
            IterativeDeepeningSearch.Search(
                position,
                SearchLimits.ForDepth(IterativeDeepeningSearch.MaximumPly + 1),
                CancellationToken.None));
    }

    [Fact]
    public void Search_SingleLegalMoveProducesPrincipalVariation()
    {
        var position = FenParser.Parse(
            "7k/8/5K2/8/8/8/8/7R w - - 0 1");

        var result = IterativeDeepeningSearch.Search(
            position,
            SearchLimits.ForDepth(2),
            CancellationToken.None);

        Assert.NotNull(result.BestMove);
        Assert.NotEmpty(result.PrincipalVariation);
        Assert.Equal(result.BestMove, result.PrincipalVariation[0]);
        Assert.Equal(2, result.CompletedDepth);
    }

    [Fact]
    public void Search_PreCanceledInfiniteLimitReturnsLegalFallback()
    {
        var position = PositionFactory.CreateStandardInitialPosition();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = IterativeDeepeningSearch.Search(
            position,
            SearchLimits.Infinite(),
            cancellation.Token);

        Assert.NotNull(result.BestMove);
        Assert.True(result.BestMove.Value.IsValid);
        Assert.Equal(0, result.CompletedDepth);
        Assert.Equal(result.BestMove, result.PrincipalVariation[0]);
    }
}
