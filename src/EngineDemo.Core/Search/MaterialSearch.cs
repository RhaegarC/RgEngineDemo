using System.Diagnostics;
using System.Threading;
using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public static class MaterialSearch
{
    public static SearchResult Search(
        Position position,
        SearchLimits limits,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(limits);

        var started = Stopwatch.GetTimestamp();
        Span<Move> moves = stackalloc Move[256];
        var moveCount = MoveGenerator.GenerateLegalMoves(position, moves);

        if (moveCount == 0)
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            return SearchResult.NoMove(
                score: 0,
                completedDepth: 0,
                nodes: 1,
                elapsed);
        }

        var fallback = moves[0];
        if (cancellationToken.IsCancellationRequested)
        {
            return new SearchResult(
                fallback,
                score: MaterialEvaluation.Evaluate(position),
                completedDepth: 0,
                principalVariation: [fallback],
                nodes: 1,
                Stopwatch.GetElapsedTime(started));
        }

        Move? bestMove = null;
        var bestScore = int.MinValue;
        long nodes = 0;

        for (var index = 0; index < moveCount; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var move = moves[index];
            var undo = position.MakeMove(move);
            nodes++;
            var score = -MaterialEvaluation.Evaluate(position);
            position.UnmakeMove(move, undo);

            if (bestMove is null || score > bestScore)
            {
                bestMove = move;
                bestScore = score;
            }
        }

        var resultMove = bestMove ?? fallback;
        var completedDepth = bestMove is null ? 0 : 1;
        var resultScore = bestMove is null
            ? MaterialEvaluation.Evaluate(position)
            : bestScore;

        return new SearchResult(
            resultMove,
            resultScore,
            completedDepth,
            principalVariation: [resultMove],
            nodes,
            Stopwatch.GetElapsedTime(started));
    }
}
