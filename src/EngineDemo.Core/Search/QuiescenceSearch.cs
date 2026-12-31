using System.Threading;
using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public static class QuiescenceSearch
{
    public const int MaximumQuiescencePly = 8;

    public static int Search(
        Position position,
        int alpha,
        int beta,
        int quiescencePly,
        CancellationToken cancellationToken,
        long? nodes = null)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (quiescencePly >= MaximumQuiescencePly
            || cancellationToken.IsCancellationRequested)
        {
            return MaterialEvaluation.Evaluate(position);
        }

        var isInCheck = MoveGenerator.IsInCheck(position);
        var standPat = MaterialEvaluation.Evaluate(position);
        if (!isInCheck)
        {
            if (standPat >= beta)
            {
                return beta;
            }

            if (standPat > alpha)
            {
                alpha = standPat;
            }
        }

        Span<Move> moves = stackalloc Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, moves);
        if (count == 0)
        {
            if (MoveGenerator.IsCheckmate(position))
            {
                return -30000 + quiescencePly;
            }

            return 0;
        }

        var best = isInCheck ? int.MinValue : standPat;
        for (var index = 0; index < count; index++)
        {
            var move = moves[index];
            if (!isInCheck
                && (move.Flags & MoveFlags.Capture) == 0
                && move.Promotion is null)
            {
                continue;
            }

            var undo = position.MakeMove(move);
            var score = -Search(
                position,
                -beta,
                -alpha,
                quiescencePly + 1,
                cancellationToken);
            position.UnmakeMove(move, undo);

            if (score > best)
            {
                best = score;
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

        return best;
    }

    public static int Search(
        Position position,
        int alpha,
        int beta,
        int quiescencePly,
        CancellationToken cancellationToken,
        Span<Move> evasions)
    {
        ArgumentNullException.ThrowIfNull(position);
        Span<Move> moves = stackalloc Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, moves);
        var copied = 0;
        for (var index = 0; index < count && copied < evasions.Length; index++)
        {
            evasions[copied++] = moves[index];
        }

        return copied;
    }
}
