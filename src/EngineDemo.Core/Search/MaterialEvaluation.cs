using System.Numerics;
using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public static class MaterialEvaluation
{
    public const int PawnValue = 100;
    public const int KnightValue = 320;
    public const int BishopValue = 330;
    public const int RookValue = 500;
    public const int QueenValue = 900;
    public const int KingValue = 0;

    public static int GetPieceValue(PieceType type) => type switch
    {
        PieceType.Pawn => PawnValue,
        PieceType.Knight => KnightValue,
        PieceType.Bishop => BishopValue,
        PieceType.Rook => RookValue,
        PieceType.Queen => QueenValue,
        PieceType.King => KingValue,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported piece type.")
    };

    public static int Evaluate(Position position)
    {
        ArgumentNullException.ThrowIfNull(position);

        var whiteScore = CountMaterial(position.Pieces.WhitePawns, PieceType.Pawn)
            + CountMaterial(position.Pieces.WhiteKnights, PieceType.Knight)
            + CountMaterial(position.Pieces.WhiteBishops, PieceType.Bishop)
            + CountMaterial(position.Pieces.WhiteRooks, PieceType.Rook)
            + CountMaterial(position.Pieces.WhiteQueens, PieceType.Queen);

        var blackScore = CountMaterial(position.Pieces.BlackPawns, PieceType.Pawn)
            + CountMaterial(position.Pieces.BlackKnights, PieceType.Knight)
            + CountMaterial(position.Pieces.BlackBishops, PieceType.Bishop)
            + CountMaterial(position.Pieces.BlackRooks, PieceType.Rook)
            + CountMaterial(position.Pieces.BlackQueens, PieceType.Queen);

        return position.SideToMove == Color.White
            ? whiteScore - blackScore
            : blackScore - whiteScore;
    }

    private static int CountMaterial(ulong bitboard, PieceType type) =>
        BitOperations.PopCount(bitboard) * GetPieceValue(type);
}
