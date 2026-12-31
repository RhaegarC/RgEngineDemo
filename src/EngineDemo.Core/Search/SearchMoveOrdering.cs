using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public static class SearchMoveOrdering
{
    public static Move[] Order(IReadOnlyList<Move> moves, Move? previousPrincipalVariation)
    {
        ArgumentNullException.ThrowIfNull(moves);
        var ordered = moves.ToArray();

        Array.Sort(ordered, (left, right) =>
            GetPriority(right, previousPrincipalVariation)
                .CompareTo(GetPriority(left, previousPrincipalVariation)));

        return ordered;
    }

    private static int GetPriority(Move move, Move? previousPrincipalVariation)
    {
        if (previousPrincipalVariation == move)
        {
            return 100000;
        }

        var priority = 0;
        if ((move.Flags & MoveFlags.Capture) != 0)
        {
            priority += 10000;
        }

        if (move.Promotion is { } promotion)
        {
            priority += 20000 + MateScoreNormalization.PieceValue(promotion);
        }

        if ((move.Flags & (MoveFlags.KingSideCastle | MoveFlags.QueenSideCastle)) != 0)
        {
            priority += 100;
        }

        return priority;
    }
}
