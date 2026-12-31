using System.Threading;
using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public sealed class MaximumPlyExceededException : InvalidOperationException
{
    public MaximumPlyExceededException(int requestedDepth, int maximumPly)
        : base($"Search depth {requestedDepth} exceeds the maximum ply {maximumPly}.")
    {
        RequestedDepth = requestedDepth;
        MaximumPly = maximumPly;
    }

    public int RequestedDepth { get; }
    public int MaximumPly { get; }
}

public sealed class IterativeDeepeningSearch
{
    public const int MaximumPly = 64;
    private const int MateScore = 30000;
    private const int MovesPerPly = 256;

    public static SearchResult Search(
        Position position,
        SearchLimits limits,
        CancellationToken cancellationToken)
    {
        return Search(
            position,
            limits,
            cancellationToken,
            new StopwatchSearchTimeSource());
    }

    public static SearchResult Search(
        Position position,
        SearchLimits limits,
        CancellationToken cancellationToken,
        ISearchTimeSource timeSource)
    {
        return Search(
            position,
            limits,
            cancellationToken,
            timeSource,
            new TranspositionTable(16384),
            null);
    }

    public static SearchResult Search(
        Position position,
        SearchLimits limits,
        CancellationToken cancellationToken,
        ISearchTimeSource timeSource,
        TranspositionTable transpositionTable,
        Action<int, SearchResult>? completedIteration)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(limits);
        ArgumentNullException.ThrowIfNull(timeSource);
        ArgumentNullException.ThrowIfNull(transpositionTable);

        if (limits.Type == SearchLimitType.Depth && limits.Depth is null)
        {
            throw new ArgumentException(
                "Iterative deepening requires an explicit positive depth limit.",
                nameof(limits));
        }

        var requestedDepth = limits.Type switch
        {
            SearchLimitType.Depth => limits.Depth!.Value,
            SearchLimitType.MoveTime => MaximumPly,
            SearchLimitType.Infinite => MaximumPly,
            _ => throw new ArgumentOutOfRangeException(nameof(limits), limits.Type, "Unsupported search limit.")
        };
        if (requestedDepth > MaximumPly)
        {
            throw new MaximumPlyExceededException(requestedDepth, MaximumPly);
        }

        var started = timeSource.GetTimestamp();
        Span<Move> rootMoves = stackalloc Move[MovesPerPly];
        var rootMoveCount = MoveGenerator.GenerateLegalMoves(position, rootMoves);
        if (rootMoveCount == 0)
        {
            return SearchResult.NoMove(
                score: 0,
                completedDepth: 0,
                nodes: 1,
                timeSource.GetElapsedTime(started));
        }

        var fallback = rootMoves[0];
        if (cancellationToken.IsCancellationRequested)
        {
            return new SearchResult(
                fallback,
                score: MaterialEvaluation.Evaluate(position),
                completedDepth: 0,
                principalVariation: [fallback],
                nodes: 1,
                timeSource.GetElapsedTime(started));
        }

        var moveStorage = new Move[MaximumPly * MovesPerPly];
        var undoStorage = new UndoState[MaximumPly];
        var principalVariation = new Move[MaximumPly];
        Move? lastCompletedMove = null;
        var lastCompletedScore = 0;
        var lastCompletedDepth = 0;
        long nodes = 0;

        for (var depth = 1; ; depth++)
        {
            if (depth > requestedDepth)
            {
                if (limits.IsInfinite)
                {
                    depth = MaximumPly;
                }
                else
                {
                    break;
                }
            }

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (limits.Type == SearchLimitType.MoveTime
                && timeSource.GetElapsedTime(started) >= limits.MoveTime!.Value)
            {
                break;
            }

            var iterationResult = SearchRoot(
                position,
                depth,
                cancellationToken,
                moveStorage,
                undoStorage,
                principalVariation,
                transpositionTable,
                ref nodes);

            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (limits.Type == SearchLimitType.MoveTime
                && timeSource.GetElapsedTime(started) >= limits.MoveTime!.Value)
            {
                break;
            }

            lastCompletedMove = iterationResult.Move;
            lastCompletedScore = iterationResult.Score;
            lastCompletedDepth = depth;

            if (completedIteration is not null)
            {
                var iterationPvCount = Math.Min(depth, principalVariation.Length);
                var iterationPv = new Move[iterationPvCount];
                for (var index = 0; index < iterationPvCount; index++)
                {
                    iterationPv[index] = principalVariation[index];
                }

                completedIteration(
                    depth,
                    new SearchResult(
                        iterationResult.Move,
                        iterationResult.Score,
                        depth,
                        iterationPv,
                        nodes,
                        timeSource.GetElapsedTime(started)));
            }
        }

        var resultMove = lastCompletedMove ?? fallback;
        var resultScore = lastCompletedMove is null
            ? MaterialEvaluation.Evaluate(position)
            : lastCompletedScore;

        var pvCount = lastCompletedDepth > 0
            ? Math.Min(lastCompletedDepth, principalVariation.Length)
            : 1;
        var pv = new Move[pvCount];
        if (lastCompletedDepth == 0)
        {
            pv[0] = fallback;
        }
        else
        {
            for (var index = 0; index < pvCount; index++)
            {
                pv[index] = principalVariation[index];
            }
        }

        return new SearchResult(
            resultMove,
            resultScore,
            lastCompletedDepth,
            pv,
            nodes,
            timeSource.GetElapsedTime(started));
    }

    private readonly record struct IterationResult(Move Move, int Score);

    private static IterationResult SearchRoot(
        Position position,
        int depth,
        CancellationToken cancellationToken,
        Move[] moveStorage,
        UndoState[] undoStorage,
        Move[] principalVariation,
        TranspositionTable transpositionTable,
        ref long nodes)
    {
        Span<Move> rootMoves = moveStorage.AsSpan(0, MovesPerPly);
        var rootMoveCount = MoveGenerator.GenerateLegalMoves(position, rootMoves);
        var rootMoveArray = rootMoves[..rootMoveCount].ToArray();
        var orderedMoves = SearchMoveOrdering.Order(rootMoveArray, principalVariation[0]);
        var bestMove = orderedMoves[0];
        var bestScore = int.MinValue;

        for (var index = 0; index < orderedMoves.Length; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var move = orderedMoves[index];
            undoStorage[0] = position.MakeMove(move);
            nodes++;
            var score = -Negamax(
                position,
                depth - 1,
                1,
                -MateScore - 1,
                MateScore + 1,
                cancellationToken,
                moveStorage,
                undoStorage,
                principalVariation,
                transpositionTable,
                ref nodes);
            position.UnmakeMove(move, undoStorage[0]);

            if (score > bestScore)
            {
                bestScore = score;
                bestMove = move;
            }
        }

        principalVariation[0] = bestMove;
        return new IterationResult(bestMove, bestScore);
    }

    private static int Negamax(
        Position position,
        int remainingDepth,
        int ply,
        int alpha,
        int beta,
        CancellationToken cancellationToken,
        Move[] moveStorage,
        UndoState[] undoStorage,
        Move[] principalVariation,
        TranspositionTable transpositionTable,
        ref long nodes)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return MaterialEvaluation.Evaluate(position);
        }

        if (ply >= MaximumPly)
        {
            throw new MaximumPlyExceededException(ply + 1, MaximumPly);
        }

        nodes++;
        var result = position.GetGameResult();
        if (result == GameResult.Checkmate)
        {
            return -MateScore + ply;
        }

        if (result is GameResult.Draw or GameResult.Stalemate)
        {
            return 0;
        }

        if (remainingDepth <= 0)
        {
            return QuiescenceSearch.Search(
                position,
                alpha,
                beta,
                0,
                cancellationToken);
        }

        if (transpositionTable.TryGet(
                position.Hash,
                remainingDepth,
                position.HalfmoveClock,
                out var entry))
        {
            if (entry.Bound == TranspositionBound.Exact)
            {
                return entry.Score;
            }

            if (entry.Bound == TranspositionBound.Lower)
            {
                alpha = Math.Max(alpha, entry.Score);
            }
            else
            {
                beta = Math.Min(beta, entry.Score);
            }

            if (alpha >= beta)
            {
                return entry.Score;
            }
        }

        var storageOffset = ply * MovesPerPly;
        Span<Move> moves = moveStorage.AsSpan(storageOffset, MovesPerPly);
        var moveCount = MoveGenerator.GenerateLegalMoves(position, moves);
        var moveArray = moves[..moveCount].ToArray();
        var orderedMoves = SearchMoveOrdering.Order(
            moveArray,
            entry.BestMove);
        var bestScore = int.MinValue;
        var originalAlpha = alpha;

        for (var index = 0; index < orderedMoves.Length; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var move = orderedMoves[index];
            undoStorage[ply] = position.MakeMove(move);
            var score = -Negamax(
                position,
                remainingDepth - 1,
                ply + 1,
                -beta,
                -alpha,
                cancellationToken,
                moveStorage,
                undoStorage,
                principalVariation,
                transpositionTable,
                ref nodes);
            position.UnmakeMove(move, undoStorage[ply]);

            if (score > bestScore)
            {
                bestScore = score;
                if (ply < principalVariation.Length)
                {
                    principalVariation[ply] = move;
                }
            }

            if (score > alpha)
            {
                alpha = score;
            }

            if (alpha >= beta)
            {
                break;
            }
        }

        var bound = bestScore <= originalAlpha
            ? TranspositionBound.Upper
            : bestScore >= beta
                ? TranspositionBound.Lower
                : TranspositionBound.Exact;
        transpositionTable.Store(
            position.Hash,
            remainingDepth,
            MateScoreNormalization.FromRoot(bestScore, ply),
            bound,
            principalVariation[ply].IsValid ? principalVariation[ply] : null,
            position.HalfmoveClock);

        return bestScore;
    }
}
