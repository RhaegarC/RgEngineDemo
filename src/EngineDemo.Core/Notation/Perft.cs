using EngineDemo.Core.Board;

namespace EngineDemo.Core.Notation;

public static class Perft
{
    public static ulong Count(Position position, int depth)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (depth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "Perft depth cannot be negative.");
        }

        if (depth == 0)
        {
            return 1;
        }

        Span<Move> moves = stackalloc Move[256];
        var moveCount = MoveGenerator.GenerateLegalMoves(position, moves);
        ulong nodes = 0;
        for (var index = 0; index < moveCount; index++)
        {
            var undo = position.MakeMove(moves[index]);
            nodes += Count(position, depth - 1);
            position.UnmakeMove(moves[index], undo);
        }

        return nodes;
    }

    public static PerftDivideResult Divide(Position position, int depth)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (depth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(depth), depth, "Divide depth must be at least one.");
        }

        Span<Move> moves = stackalloc Move[256];
        var moveCount = MoveGenerator.GenerateLegalMoves(position, moves);
        var entries = new PerftDivideEntry[moveCount];
        for (var index = 0; index < moveCount; index++)
        {
            var move = moves[index];
            var undo = position.MakeMove(move);
            var nodes = Count(position, depth - 1);
            position.UnmakeMove(move, undo);
            entries[index] = new PerftDivideEntry(move, nodes);
        }

        return new PerftDivideResult(entries);
    }
}

public readonly record struct PerftDivideEntry(Move Move, ulong Nodes);

public sealed class PerftDivideResult
{
    internal PerftDivideResult(PerftDivideEntry[] entries)
    {
        Values = entries;
    }

    public IReadOnlyList<PerftDivideEntry> Values { get; }
    public int Count => Values.Count;
}
