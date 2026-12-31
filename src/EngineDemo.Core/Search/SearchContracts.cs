using System.Collections.ObjectModel;
using System.Diagnostics;
using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public enum SearchLimitType
{
    Depth,
    MoveTime,
    Infinite
}

public sealed class SearchLimits
{
    private SearchLimits(
        SearchLimitType type,
        int? depth,
        TimeSpan? moveTime)
    {
        Type = type;
        Depth = depth;
        MoveTime = moveTime;
    }

    public SearchLimitType Type { get; }
    public int? Depth { get; }
    public TimeSpan? MoveTime { get; }
    public bool IsInfinite => Type == SearchLimitType.Infinite;

    public static SearchLimits ForDepth(int depth)
    {
        if (depth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "Search depth must be at least one.");
        }

        return new SearchLimits(SearchLimitType.Depth, depth, null);
    }

    public static SearchLimits ForMoveTime(TimeSpan moveTime)
    {
        if (moveTime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(moveTime),
                moveTime,
                "Move time must be positive.");
        }

        return new SearchLimits(SearchLimitType.MoveTime, null, moveTime);
    }

    public static SearchLimits Infinite() =>
        new(SearchLimitType.Infinite, null, null);
}

public sealed class SearchResult
{
    private readonly ReadOnlyCollection<Move> _principalVariation;

    public SearchResult(
        Move? bestMove,
        int score,
        int completedDepth,
        IEnumerable<Move> principalVariation,
        long nodes,
        TimeSpan elapsed)
    {
        if (completedDepth < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(completedDepth),
                completedDepth,
                "Completed depth cannot be negative.");
        }

        if (nodes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(nodes), nodes, "Node count cannot be negative.");
        }

        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, "Elapsed time cannot be negative.");
        }

        ArgumentNullException.ThrowIfNull(principalVariation);

        var moves = principalVariation.ToArray();
        if (bestMove is not null && !bestMove.Value.IsValid)
        {
            throw new ArgumentException("Best move must be a valid move.", nameof(bestMove));
        }

        if (bestMove is null && moves.Length != 0)
        {
            throw new ArgumentException(
                "A no-move result cannot contain a principal variation.",
                nameof(principalVariation));
        }

        BestMove = bestMove;
        Score = score;
        CompletedDepth = completedDepth;
        _principalVariation = Array.AsReadOnly(moves);
        Nodes = nodes;
        Elapsed = elapsed;
    }

    public Move? BestMove { get; }
    public int Score { get; }
    public int CompletedDepth { get; }
    public IReadOnlyList<Move> PrincipalVariation => _principalVariation;
    public long Nodes { get; }
    public TimeSpan Elapsed { get; }

    public static SearchResult NoMove(
        int score = 0,
        int completedDepth = 0,
        long nodes = 0,
        TimeSpan? elapsed = null) =>
        new(
            bestMove: null,
            score,
            completedDepth,
            Array.Empty<Move>(),
            nodes,
            elapsed ?? TimeSpan.Zero);
}

public interface ISearchTimeSource
{
    long GetTimestamp();
    TimeSpan GetElapsedTime(long startingTimestamp);
}

public sealed class StopwatchSearchTimeSource : ISearchTimeSource
{
    public long GetTimestamp() => Stopwatch.GetTimestamp();

    public TimeSpan GetElapsedTime(long startingTimestamp) =>
        Stopwatch.GetElapsedTime(startingTimestamp);
}
