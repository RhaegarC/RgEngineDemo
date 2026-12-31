using EngineDemo.Core.Board;

namespace EngineDemo.Core.Notation;

public static class UciMove
{
    public static string Format(Move move)
    {
        if (!move.IsValid)
        {
            throw new ArgumentException("Move must be valid.", nameof(move));
        }

        var text = $"{move.From}{move.To}";
        if (move.Promotion is { } promotion)
        {
            text += promotion switch
            {
                PieceType.Queen => "q",
                PieceType.Rook => "r",
                PieceType.Bishop => "b",
                PieceType.Knight => "n",
                _ => throw new ArgumentException("Promotion piece is not supported.", nameof(move))
            };
        }

        return text;
    }

    public static Move Parse(Position position, string? text)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (text is null
            || text.Length is not (4 or 5)
            || !Square.TryParse(text[..2], out var from)
            || !Square.TryParse(text.Substring(2, 2), out var to))
        {
            throw new ArgumentException("A UCI move must use two lowercase coordinate squares.", nameof(text));
        }

        PieceType? promotion = text.Length == 5
            ? text[4] switch
            {
                'q' => PieceType.Queen,
                'r' => PieceType.Rook,
                'b' => PieceType.Bishop,
                'n' => PieceType.Knight,
                _ => throw new ArgumentException("A UCI promotion suffix must be lowercase q, r, b, or n.", nameof(text))
            }
            : null;

        Span<Move> buffer = stackalloc Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, buffer);
        for (var index = 0; index < count; index++)
        {
            var move = buffer[index];
            if (move.From == from && move.To == to && move.Promotion == promotion)
            {
                return move;
            }
        }

        throw new ArgumentException("The UCI move is not legal in the current position.", nameof(text));
    }
}
