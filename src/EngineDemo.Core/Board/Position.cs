using System.Collections.ObjectModel;
using System.Numerics;

namespace EngineDemo.Core.Board;

[Flags]
public enum CastlingRights : byte
{
    None = 0,
    WhiteKingSide = 1,
    WhiteQueenSide = 2,
    BlackKingSide = 4,
    BlackQueenSide = 8
}

public readonly record struct PieceBitboards
{
    public PieceBitboards(
        ulong whitePawns = 0,
        ulong whiteKnights = 0,
        ulong whiteBishops = 0,
        ulong whiteRooks = 0,
        ulong whiteQueens = 0,
        ulong whiteKing = 0,
        ulong blackPawns = 0,
        ulong blackKnights = 0,
        ulong blackBishops = 0,
        ulong blackRooks = 0,
        ulong blackQueens = 0,
        ulong blackKing = 0)
    {
        WhitePawns = whitePawns;
        WhiteKnights = whiteKnights;
        WhiteBishops = whiteBishops;
        WhiteRooks = whiteRooks;
        WhiteQueens = whiteQueens;
        WhiteKing = whiteKing;
        BlackPawns = blackPawns;
        BlackKnights = blackKnights;
        BlackBishops = blackBishops;
        BlackRooks = blackRooks;
        BlackQueens = blackQueens;
        BlackKing = blackKing;
    }

    public ulong WhitePawns { get; }
    public ulong WhiteKnights { get; }
    public ulong WhiteBishops { get; }
    public ulong WhiteRooks { get; }
    public ulong WhiteQueens { get; }
    public ulong WhiteKing { get; }
    public ulong BlackPawns { get; }
    public ulong BlackKnights { get; }
    public ulong BlackBishops { get; }
    public ulong BlackRooks { get; }
    public ulong BlackQueens { get; }
    public ulong BlackKing { get; }

    public ulong WhiteOccupancy =>
        WhitePawns | WhiteKnights | WhiteBishops | WhiteRooks | WhiteQueens | WhiteKing;

    public ulong BlackOccupancy =>
        BlackPawns | BlackKnights | BlackBishops | BlackRooks | BlackQueens | BlackKing;

    public ulong TotalOccupancy => WhiteOccupancy | BlackOccupancy;
}

public sealed class Position : IEquatable<Position>
{
    private const CastlingRights AllCastlingRights =
        CastlingRights.WhiteKingSide
        | CastlingRights.WhiteQueenSide
        | CastlingRights.BlackKingSide
        | CastlingRights.BlackQueenSide;

    private readonly List<ulong> _positionHistory;
    private readonly ReadOnlyCollection<ulong> _positionHistoryView;
    private readonly List<ulong> _repetitionHistory;

    public Position(
        PieceBitboards pieces,
        Color sideToMove = Color.White,
        CastlingRights castlingRights = CastlingRights.None,
        Square? enPassantTarget = null,
        int halfmoveClock = 0,
        int fullmoveNumber = 1)
    {
        if (sideToMove is not Color.White and not Color.Black)
        {
            throw new ArgumentOutOfRangeException(nameof(sideToMove), sideToMove, "Side to move must be White or Black.");
        }

        if ((castlingRights & ~AllCastlingRights) != CastlingRights.None)
        {
            throw new ArgumentOutOfRangeException(nameof(castlingRights), castlingRights, "Castling rights contain unsupported flags.");
        }

        if (halfmoveClock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(halfmoveClock), halfmoveClock, "Halfmove clock cannot be negative.");
        }

        if (fullmoveNumber < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(fullmoveNumber), fullmoveNumber, "Fullmove number must be at least one.");
        }

        if (enPassantTarget.HasValue && !enPassantTarget.Value.IsValid)
        {
            throw new ArgumentException("En-passant target must be a valid square.", nameof(enPassantTarget));
        }

        ValidateDisjointPieceBitboards(pieces);

        if (Bitboard.PopCount(pieces.WhiteKing) != 1)
        {
            throw new ArgumentException("Position must contain exactly one white king.", nameof(pieces));
        }

        if (Bitboard.PopCount(pieces.BlackKing) != 1)
        {
            throw new ArgumentException("Position must contain exactly one black king.", nameof(pieces));
        }

        Pieces = pieces;
        SideToMove = sideToMove;
        CastlingRights = castlingRights;
        EnPassantTarget = enPassantTarget;
        HalfmoveClock = halfmoveClock;
        FullmoveNumber = fullmoveNumber;
        UpdateOccupancies(pieces);
        Hash = PositionHash.Compute(pieces, sideToMove, castlingRights, enPassantTarget);
        _positionHistory = new List<ulong> { Hash };
        _positionHistoryView = _positionHistory.AsReadOnly();
        _repetitionHistory = new List<ulong>();
        var initialNormalizedTarget = GetNormalizedEnPassantTarget();
        _repetitionHistory.Add(
            PositionHash.Compute(pieces, sideToMove, castlingRights, initialNormalizedTarget));
    }

    public PieceBitboards Pieces { get; private set; }

    public Color SideToMove { get; private set; }

    public CastlingRights CastlingRights { get; private set; }

    public Square? EnPassantTarget { get; private set; }

    public int HalfmoveClock { get; private set; }

    public int FullmoveNumber { get; private set; }

    public ulong Hash { get; private set; }

    public ulong WhiteOccupancy { get; private set; }

    public ulong BlackOccupancy { get; private set; }

    public ulong TotalOccupancy { get; private set; }

    public IReadOnlyList<ulong> PositionHistory => _positionHistoryView;

    public ulong GetNormalizedRepetitionKey()
    {
        return PositionHash.Compute(
            Pieces,
            SideToMove,
            CastlingRights,
            GetNormalizedEnPassantTarget());
    }

    public int GetRepetitionCount()
    {
        var key = GetNormalizedRepetitionKey();
        var count = 0;
        foreach (var historyKey in _repetitionHistory)
        {
            if (historyKey == key)
            {
                count++;
            }
        }

        return count;
    }

    public bool IsFiftyMoveDraw() => HalfmoveClock >= 100;

    public bool IsAutomatic75MoveDraw() => HalfmoveClock >= 150;

    public bool IsInsufficientMaterial()
    {
        if (Pieces.WhitePawns != 0 || Pieces.BlackPawns != 0
            || Pieces.WhiteRooks != 0 || Pieces.BlackRooks != 0
            || Pieces.WhiteQueens != 0 || Pieces.BlackQueens != 0)
        {
            return false;
        }

        var whiteMinorCount = BitOperations.PopCount(Pieces.WhiteKnights) + BitOperations.PopCount(Pieces.WhiteBishops);
        var blackMinorCount = BitOperations.PopCount(Pieces.BlackKnights) + BitOperations.PopCount(Pieces.BlackBishops);

        if (whiteMinorCount == 0 && blackMinorCount == 0)
        {
            return true;
        }

        if (whiteMinorCount == 1 && blackMinorCount == 0
            && Pieces.WhiteKnights != 0 ^ Pieces.WhiteBishops != 0)
        {
            return true;
        }

        if (blackMinorCount == 1 && whiteMinorCount == 0
            && Pieces.BlackKnights != 0 ^ Pieces.BlackBishops != 0)
        {
            return true;
        }

        if (Pieces.WhiteKnights == 0 && Pieces.BlackKnights == 0
            && whiteMinorCount == 1 && blackMinorCount == 1)
        {
            var whiteBishopSquare = BitOperations.TrailingZeroCount(Pieces.WhiteBishops);
            var blackBishopSquare = BitOperations.TrailingZeroCount(Pieces.BlackBishops);
            return ((whiteBishopSquare % 8 + whiteBishopSquare / 8) & 1)
                == ((blackBishopSquare % 8 + blackBishopSquare / 8) & 1);
        }

        return false;
    }

    public GameResult GetGameResult()
    {
        if (MoveGenerator.IsCheckmate(this))
        {
            return GameResult.Checkmate;
        }

        if (IsAutomatic75MoveDraw() || GetRepetitionCount() >= 5 || IsInsufficientMaterial())
        {
            return GameResult.Draw;
        }

        if (IsFiftyMoveDraw() || GetRepetitionCount() >= 3)
        {
            return GameResult.Draw;
        }

        if (MoveGenerator.IsStalemate(this))
        {
            return GameResult.Stalemate;
        }

        return GameResult.Ongoing;
    }

    private Square? GetNormalizedEnPassantTarget()
    {
        if (!EnPassantTarget.HasValue)
        {
            return null;
        }

        Span<Move> pseudoMoves = stackalloc Move[256];
        var moveCount = MoveGenerator.GeneratePseudoLegalMoves(this, pseudoMoves);
        for (var index = 0; index < moveCount; index++)
        {
            var move = pseudoMoves[index];
            if ((move.Flags & MoveFlags.EnPassant) == 0
                || move.To != EnPassantTarget)
            {
                continue;
            }

            var undo = MakeMove(move);
            var movingColor = undo.PreviousSideToMove;
            var king = movingColor == Color.White ? Pieces.WhiteKing : Pieces.BlackKing;
            var kingSquareIndex = BitOperations.TrailingZeroCount(king);
            var attackingColor = movingColor == Color.White ? Color.Black : Color.White;
            var kingIsSafe = !AttackGenerator.IsSquareAttacked(
                this,
                new Square(kingSquareIndex),
                attackingColor);
            UnmakeMove(move, undo);

            if (kingIsSafe)
            {
                return EnPassantTarget;
            }
        }

        return null;
    }

    /// <summary>
    /// Applies an ordinary move. Piece geometry and king safety are not checked here.
    /// </summary>
    public UndoState MakeMove(Move move)
    {
        ValidateSupportedMove(move);

        if (!TryGetPieceAt(Pieces, move.From, out var movingPiece))
        {
            throw new InvalidOperationException($"There is no piece on {move.From}.");
        }

        if (movingPiece.Color != SideToMove)
        {
            throw new InvalidOperationException("The move source must contain a piece of the side to move.");
        }

        if ((move.Flags & (MoveFlags.KingSideCastle | MoveFlags.QueenSideCastle)) != 0)
        {
            ValidateCastlingMove(move, movingPiece);
        }

        var isEnPassant = (move.Flags & MoveFlags.EnPassant) != 0;
        var hasCapturedPiece = TryGetPieceAt(Pieces, move.To, out var destinationPiece);
        Square? capturedSquare = null;
        if (isEnPassant)
        {
            ValidateEnPassantMove(move, movingPiece);
            hasCapturedPiece = false;
            capturedSquare = new Square(
                move.To.Index - (movingPiece.Color == Color.White ? 8 : -8));
            if (!TryGetPieceAt(Pieces, capturedSquare.Value, out var capturedPawn)
                || capturedPawn != new Piece(
                    movingPiece.Color == Color.White ? Color.Black : Color.White,
                    PieceType.Pawn))
            {
                throw new InvalidOperationException("En-passant must capture a valid enemy pawn.");
            }

            hasCapturedPiece = true;
            destinationPiece = capturedPawn;
        }
        if (hasCapturedPiece && destinationPiece.Color == movingPiece.Color)
        {
            throw new InvalidOperationException("A move cannot capture a piece of the moving side.");
        }

        if (hasCapturedPiece && destinationPiece.Type == PieceType.King)
        {
            throw new InvalidOperationException("A move cannot capture a king.");
        }

        var isCapture = (move.Flags & MoveFlags.Capture) != 0;
        if (isCapture != hasCapturedPiece)
        {
            throw new InvalidOperationException("Capture flag must match whether the destination contains an enemy piece.");
        }

        if (movingPiece.Type == PieceType.Pawn && !isEnPassant)
        {
            ValidatePawnMove(move, movingPiece.Color, hasCapturedPiece);
        }
        else if ((move.Flags & MoveFlags.DoublePawnPush) != 0)
        {
            throw new InvalidOperationException("Only a pawn can make a double pawn push.");
        }

        var nextCastlingRights = UpdateCastlingRights(
            CastlingRights,
            movingPiece,
            move.From,
            hasCapturedPiece ? destinationPiece : null,
            move.To);
        var nextSideToMove = OppositeColor(SideToMove);
        var nextHalfmoveClock = movingPiece.Type == PieceType.Pawn || hasCapturedPiece
            ? 0
            : checked(HalfmoveClock + 1);
        var nextFullmoveNumber = SideToMove == Color.Black
            ? checked(FullmoveNumber + 1)
            : FullmoveNumber;
        Square? nextEnPassantTarget = (move.Flags & MoveFlags.DoublePawnPush) != 0
            ? new Square((move.From.Index + move.To.Index) / 2)
            : null;
        var nextPieces = ApplyMoveToPieces(
            Pieces,
            movingPiece,
            move,
            hasCapturedPiece ? destinationPiece : null,
            capturedSquare);
        var nextHash = PositionHash.Compute(
            nextPieces,
            nextSideToMove,
            nextCastlingRights,
            nextEnPassantTarget);
        var undoState = new UndoState(
            hasCapturedPiece ? destinationPiece : null,
            capturedSquare ?? (hasCapturedPiece ? move.To : null),
            SideToMove,
            CastlingRights,
            EnPassantTarget,
            HalfmoveClock,
            FullmoveNumber,
            Hash);

        _positionHistory.Add(nextHash);
        Pieces = nextPieces;
        SideToMove = nextSideToMove;
        CastlingRights = nextCastlingRights;
        EnPassantTarget = nextEnPassantTarget;
        HalfmoveClock = nextHalfmoveClock;
        FullmoveNumber = nextFullmoveNumber;
        Hash = nextHash;
        UpdateOccupancies(nextPieces);
        _repetitionHistory.Add(GetNormalizedRepetitionKey());

        return undoState;
    }

    public void UnmakeMove(Move move, UndoState undoState)
    {
        ValidateSupportedMove(move);

        if (!undoState.IsValid)
        {
            throw new ArgumentException("Undo state is invalid.", nameof(undoState));
        }

        if (_positionHistory.Count < 2
            || _positionHistory[^1] != Hash
            || _positionHistory[^2] != undoState.PreviousHash)
        {
            throw new InvalidOperationException("Undo state does not match the most recently made move.");
        }

        if (SideToMove != OppositeColor(undoState.PreviousSideToMove))
        {
            throw new InvalidOperationException("Undo state does not match the current side to move.");
        }

        if (!TryGetPieceAt(Pieces, move.To, out var movingPiece)
            || movingPiece.Color != undoState.PreviousSideToMove)
        {
            throw new InvalidOperationException("The moved piece is not on the move destination.");
        }

        if (move.Promotion.HasValue)
        {
            if (movingPiece != new Piece(
                undoState.PreviousSideToMove,
                move.Promotion.Value))
            {
                throw new InvalidOperationException("The promoted piece does not match the move.");
            }

            movingPiece = new Piece(
                undoState.PreviousSideToMove,
                PieceType.Pawn);
        }

        if (TryGetPieceAt(Pieces, move.From, out _))
        {
            throw new InvalidOperationException("The move source must be empty before unmaking the move.");
        }

        var isCapture = (move.Flags & MoveFlags.Capture) != 0;
        if (isCapture != undoState.CapturedPiece.HasValue
            || isCapture != undoState.CapturedSquare.HasValue)
        {
            throw new InvalidOperationException("Undo capture data does not match the move.");
        }

        if (isCapture
            && (undoState.CapturedPiece!.Value.Color != OppositeColor(undoState.PreviousSideToMove)
                || undoState.CapturedPiece.Value.Type == PieceType.King))
        {
            throw new InvalidOperationException("Undo capture data does not match the move destination.");
        }

        var isEnPassantUndo = (move.Flags & MoveFlags.EnPassant) != 0;
        if (isEnPassantUndo
            && (undoState.CapturedPiece != new Piece(
                    OppositeColor(undoState.PreviousSideToMove),
                    PieceType.Pawn)
                || undoState.CapturedSquare != new Square(
                    move.To.Index - (undoState.PreviousSideToMove == Color.White ? 8 : -8))))
        {
            throw new InvalidOperationException("Undo capture data does not match the en-passant move.");
        }
        if (isCapture && !isEnPassantUndo && undoState.CapturedSquare != move.To)
        {
            throw new InvalidOperationException("Undo capture data does not match the move destination.");
        }

        var expectedCastlingRights = UpdateCastlingRights(
            undoState.PreviousCastlingRights,
            movingPiece,
            move.From,
            undoState.CapturedPiece,
            move.To);
        Square? expectedEnPassantTarget = (move.Flags & MoveFlags.DoublePawnPush) != 0
            ? new Square((move.From.Index + move.To.Index) / 2)
            : null;
        var expectedHalfmoveClock = movingPiece.Type == PieceType.Pawn || isCapture
            ? 0
            : checked(undoState.PreviousHalfmoveClock + 1);
        var expectedFullmoveNumber = undoState.PreviousSideToMove == Color.Black
            ? checked(undoState.PreviousFullmoveNumber + 1)
            : undoState.PreviousFullmoveNumber;

        if (CastlingRights != expectedCastlingRights
            || EnPassantTarget != expectedEnPassantTarget
            || HalfmoveClock != expectedHalfmoveClock
            || FullmoveNumber != expectedFullmoveNumber)
        {
            throw new InvalidOperationException("Undo state does not match the current position metadata.");
        }

        var restoredPieces = ApplyMoveToPieces(
            Pieces,
            movingPiece,
            move,
            undoState.CapturedPiece,
            undoState.CapturedSquare,
            reverse: true);
        var restoredHash = PositionHash.Compute(
            restoredPieces,
            undoState.PreviousSideToMove,
            undoState.PreviousCastlingRights,
            undoState.PreviousEnPassantTarget);
        if (restoredHash != undoState.PreviousHash)
        {
            throw new InvalidOperationException("Undo state does not restore the previous position hash.");
        }

        _positionHistory.RemoveAt(_positionHistory.Count - 1);
        _repetitionHistory.RemoveAt(_repetitionHistory.Count - 1);
        Pieces = restoredPieces;
        SideToMove = undoState.PreviousSideToMove;
        CastlingRights = undoState.PreviousCastlingRights;
        EnPassantTarget = undoState.PreviousEnPassantTarget;
        HalfmoveClock = undoState.PreviousHalfmoveClock;
        FullmoveNumber = undoState.PreviousFullmoveNumber;
        Hash = undoState.PreviousHash;
        UpdateOccupancies(restoredPieces);
    }

    public bool Equals(Position? other) =>
        other is not null
        && Pieces == other.Pieces
        && SideToMove == other.SideToMove
        && CastlingRights == other.CastlingRights
        && EnPassantTarget == other.EnPassantTarget
        && HalfmoveClock == other.HalfmoveClock
        && FullmoveNumber == other.FullmoveNumber
        && Hash == other.Hash;

    public override bool Equals(object? obj) => obj is Position other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(
            Pieces,
            SideToMove,
            CastlingRights,
            EnPassantTarget,
            HalfmoveClock,
            FullmoveNumber,
            Hash);

    public static bool operator ==(Position? left, Position? right) =>
        ReferenceEquals(left, right) || left is not null && left.Equals(right);

    public static bool operator !=(Position? left, Position? right) => !(left == right);

    private static void ValidateSupportedMove(Move move)
    {
        if (!move.IsValid)
        {
            throw new ArgumentException("Move must be valid.", nameof(move));
        }

    }

    private void ValidateEnPassantMove(Move move, Piece movingPawn)
    {
        if (movingPawn.Type != PieceType.Pawn)
        {
            throw new InvalidOperationException("Only a pawn can make en passant.");
        }

        if (!EnPassantTarget.HasValue || move.To != EnPassantTarget.Value)
        {
            throw new InvalidOperationException("En-passant target is missing or does not match the move.");
        }

        var direction = movingPawn.Color == Color.White ? 1 : -1;
        var rankDelta = move.To.Rank - move.From.Rank;
        var fileDelta = Math.Abs(move.To.File - move.From.File);
        if (rankDelta != direction || fileDelta != 1)
        {
            throw new InvalidOperationException("En-passant must move one pawn rank diagonally.");
        }

        if (TryGetPieceAt(Pieces, move.To, out _))
        {
            throw new InvalidOperationException("The en-passant destination must be empty.");
        }
    }

    private void ValidatePawnMove(Move move, Color color, bool hasCapturedPiece)
    {
        var direction = color == Color.White ? 1 : -1;
        var rankDelta = move.To.Rank - move.From.Rank;
        var fileDelta = move.To.File - move.From.File;
        var isDoublePawnPush = (move.Flags & MoveFlags.DoublePawnPush) != 0;

        var promotionRank = color == Color.White ? 7 : 0;
        var reachesPromotionRank = move.To.Rank == promotionRank;
        if (reachesPromotionRank != move.Promotion.HasValue)
        {
            throw new InvalidOperationException(
                "A pawn reaching the final rank must promote, and only a final-rank pawn may promote.");
        }

        if (isDoublePawnPush)
        {
            var startingRank = color == Color.White ? 1 : 6;
            if (move.From.Rank != startingRank
                || fileDelta != 0
                || rankDelta != 2 * direction
                || hasCapturedPiece)
            {
                throw new InvalidOperationException("Double pawn push must move two clear squares from the starting rank.");
            }

            var intermediateSquare = new Square(move.From.Index + direction * 8);
            if (Bitboard.IsSet(TotalOccupancy, intermediateSquare))
            {
                throw new InvalidOperationException("Double pawn push path must be clear.");
            }

            return;
        }

        if (hasCapturedPiece)
        {
            if (Math.Abs(fileDelta) != 1 || rankDelta != direction)
            {
                throw new InvalidOperationException("A pawn capture must move one rank diagonally forward.");
            }
        }
        else if (fileDelta != 0 || rankDelta != direction)
        {
            throw new InvalidOperationException("A quiet pawn move must move one square forward.");
        }
    }

    private void ValidateCastlingMove(Move move, Piece movingPiece)
    {
        if (movingPiece.Type != PieceType.King)
        {
            throw new InvalidOperationException("Only a king can castle.");
        }

        var isKingSide = (move.Flags & MoveFlags.KingSideCastle) != 0;
        var isQueenSide = (move.Flags & MoveFlags.QueenSideCastle) != 0;
        if (isKingSide == isQueenSide)
        {
            throw new InvalidOperationException("A castling move must specify exactly one castle side.");
        }

        var rank = movingPiece.Color == Color.White ? 0 : 7;
        var kingSquare = new Square(rank * 8 + 4);
        var rookSquare = new Square(rank * 8 + (isKingSide ? 7 : 0));
        var transitSquare = new Square(rank * 8 + (isKingSide ? 5 : 3));
        var destinationSquare = new Square(rank * 8 + (isKingSide ? 6 : 2));
        var requiredRight = (movingPiece.Color, isKingSide) switch
        {
            (Color.White, true) => CastlingRights.WhiteKingSide,
            (Color.White, false) => CastlingRights.WhiteQueenSide,
            (Color.Black, true) => CastlingRights.BlackKingSide,
            (Color.Black, false) => CastlingRights.BlackQueenSide,
            _ => throw new InvalidOperationException("Invalid castling color.")
        };

        if (move.From != kingSquare || move.To != destinationSquare)
        {
            throw new InvalidOperationException("A castling move must use the king's home and destination squares.");
        }

        if ((CastlingRights & requiredRight) == CastlingRights.None)
        {
            throw new InvalidOperationException("The required castling right is missing.");
        }

        if (!TryGetPieceAt(Pieces, rookSquare, out var rook)
            || rook != new Piece(movingPiece.Color, PieceType.Rook))
        {
            throw new InvalidOperationException("The castling rook is missing or misplaced.");
        }

        var emptyMask = isKingSide
            ? (rank == 0 ? 1UL << 5 | 1UL << 6 : 1UL << 61 | 1UL << 62)
            : (rank == 0 ? 1UL << 1 | 1UL << 2 | 1UL << 3 : 1UL << 57 | 1UL << 58 | 1UL << 59);
        if ((TotalOccupancy & emptyMask) != 0)
        {
            throw new InvalidOperationException("The castling path is blocked.");
        }

        var attackingColor = movingPiece.Color == Color.White ? Color.Black : Color.White;
        if (AttackGenerator.IsSquareAttacked(this, kingSquare, attackingColor)
            || AttackGenerator.IsSquareAttacked(this, transitSquare, attackingColor))
        {
            throw new InvalidOperationException("The king cannot castle through or out of check.");
        }

        var transitPieces = ApplyMoveToPieces(
            Pieces,
            movingPiece,
            new Move(kingSquare, transitSquare),
            capturedPiece: null);
        var transitPosition = new Position(
            transitPieces,
            SideToMove,
            CastlingRights,
            EnPassantTarget,
            HalfmoveClock,
            FullmoveNumber);
        if (AttackGenerator.IsSquareAttacked(transitPosition, transitSquare, attackingColor))
        {
            throw new InvalidOperationException("The king cannot castle through check.");
        }

        var destinationPieces = ApplyMoveToPieces(
            transitPieces,
            movingPiece,
            new Move(transitSquare, destinationSquare),
            capturedPiece: null);
        var rookDestination = new Square(rank * 8 + (isKingSide ? 5 : 3));
        destinationPieces = ApplyMoveToPieces(
            destinationPieces,
            new Piece(movingPiece.Color, PieceType.Rook),
            new Move(rookSquare, rookDestination),
            capturedPiece: null);
        var destinationPosition = new Position(
            destinationPieces,
            SideToMove,
            CastlingRights,
            EnPassantTarget,
            HalfmoveClock,
            FullmoveNumber);
        if (AttackGenerator.IsSquareAttacked(destinationPosition, destinationSquare, attackingColor))
        {
            throw new InvalidOperationException("The king cannot castle into check.");
        }
    }

    private static PieceBitboards ApplyMoveToPieces(
        PieceBitboards pieces,
        Piece movingPiece,
        Move move,
        Piece? capturedPiece,
        Square? capturedSquare = null,
        bool reverse = false)
    {
        Span<ulong> bitboards = stackalloc ulong[]
        {
            pieces.WhitePawns,
            pieces.WhiteKnights,
            pieces.WhiteBishops,
            pieces.WhiteRooks,
            pieces.WhiteQueens,
            pieces.WhiteKing,
            pieces.BlackPawns,
            pieces.BlackKnights,
            pieces.BlackBishops,
            pieces.BlackRooks,
            pieces.BlackQueens,
            pieces.BlackKing
        };
        var movingPieceIndex = GetPieceIndex(movingPiece);
        var fromMask = 1UL << move.From.Index;
        var toMask = 1UL << move.To.Index;

        if (reverse)
        {
            var promotedPieceIndex = move.Promotion.HasValue
                ? GetPieceIndex(new Piece(movingPiece.Color, move.Promotion.Value))
                : movingPieceIndex;
            bitboards[promotedPieceIndex] &= ~toMask;
            bitboards[movingPieceIndex] |= fromMask;
            if (capturedPiece.HasValue)
            {
                var restoreMask = capturedSquare.HasValue
                    ? 1UL << capturedSquare.Value.Index
                    : toMask;
                bitboards[GetPieceIndex(capturedPiece.Value)] |= restoreMask;
            }
            if (movingPiece.Type == PieceType.King
                && (move.Flags & (MoveFlags.KingSideCastle | MoveFlags.QueenSideCastle)) != 0)
            {
                var rank = movingPiece.Color == Color.White ? 0 : 7;
                var isKingSide = (move.Flags & MoveFlags.KingSideCastle) != 0;
                var rookHome = new Square(rank * 8 + (isKingSide ? 7 : 0));
                var rookDestination = new Square(rank * 8 + (isKingSide ? 5 : 3));
                var rookIndex = GetPieceIndex(new Piece(movingPiece.Color, PieceType.Rook));
                bitboards[rookIndex] &= ~(1UL << rookDestination.Index);
                bitboards[rookIndex] |= 1UL << rookHome.Index;
            }
        }
        else
        {
            bitboards[movingPieceIndex] &= ~fromMask;
            if (capturedPiece.HasValue)
            {
                var captureMask = capturedSquare.HasValue
                    ? 1UL << capturedSquare.Value.Index
                    : toMask;
                bitboards[GetPieceIndex(capturedPiece.Value)] &= ~captureMask;
            }

            var promotedPieceIndex = move.Promotion.HasValue
                ? GetPieceIndex(new Piece(movingPiece.Color, move.Promotion.Value))
                : movingPieceIndex;
            bitboards[promotedPieceIndex] |= toMask;
            if (movingPiece.Type == PieceType.King
                && (move.Flags & (MoveFlags.KingSideCastle | MoveFlags.QueenSideCastle)) != 0)
            {
                var rank = movingPiece.Color == Color.White ? 0 : 7;
                var isKingSide = (move.Flags & MoveFlags.KingSideCastle) != 0;
                var rookHome = new Square(rank * 8 + (isKingSide ? 7 : 0));
                var rookDestination = new Square(rank * 8 + (isKingSide ? 5 : 3));
                var rookIndex = GetPieceIndex(new Piece(movingPiece.Color, PieceType.Rook));
                bitboards[rookIndex] &= ~(1UL << rookHome.Index);
                bitboards[rookIndex] |= 1UL << rookDestination.Index;
            }
        }

        return new PieceBitboards(
            whitePawns: bitboards[0],
            whiteKnights: bitboards[1],
            whiteBishops: bitboards[2],
            whiteRooks: bitboards[3],
            whiteQueens: bitboards[4],
            whiteKing: bitboards[5],
            blackPawns: bitboards[6],
            blackKnights: bitboards[7],
            blackBishops: bitboards[8],
            blackRooks: bitboards[9],
            blackQueens: bitboards[10],
            blackKing: bitboards[11]);
    }

    private static bool TryGetPieceAt(PieceBitboards pieces, Square square, out Piece piece)
    {
        Span<ulong> bitboards = stackalloc ulong[]
        {
            pieces.WhitePawns,
            pieces.WhiteKnights,
            pieces.WhiteBishops,
            pieces.WhiteRooks,
            pieces.WhiteQueens,
            pieces.WhiteKing,
            pieces.BlackPawns,
            pieces.BlackKnights,
            pieces.BlackBishops,
            pieces.BlackRooks,
            pieces.BlackQueens,
            pieces.BlackKing
        };
        var mask = 1UL << square.Index;

        for (var index = 0; index < bitboards.Length; index++)
        {
            if ((bitboards[index] & mask) != 0)
            {
                piece = new Piece((Color)(index / 6), (PieceType)(index % 6));
                return true;
            }
        }

        piece = default;
        return false;
    }

    private static int GetPieceIndex(Piece piece) =>
        ((int)piece.Color * 6) + (int)piece.Type;

    private static CastlingRights UpdateCastlingRights(
        CastlingRights rights,
        Piece movingPiece,
        Square from,
        Piece? capturedPiece,
        Square to)
    {
        if (movingPiece.Type == PieceType.King)
        {
            rights &= movingPiece.Color == Color.White
                ? ~(CastlingRights.WhiteKingSide | CastlingRights.WhiteQueenSide)
                : ~(CastlingRights.BlackKingSide | CastlingRights.BlackQueenSide);
        }

        if (movingPiece.Type == PieceType.Rook)
        {
            rights &= ~RookCastlingRight(movingPiece.Color, from);
        }

        if (capturedPiece is { Type: PieceType.Rook } rook)
        {
            rights &= ~RookCastlingRight(rook.Color, to);
        }

        return rights;
    }

    private static CastlingRights RookCastlingRight(Color color, Square square) =>
        (color, square.Index) switch
        {
            (Color.White, 0) => CastlingRights.WhiteQueenSide,
            (Color.White, 7) => CastlingRights.WhiteKingSide,
            (Color.Black, 56) => CastlingRights.BlackQueenSide,
            (Color.Black, 63) => CastlingRights.BlackKingSide,
            _ => CastlingRights.None
        };

    private static Color OppositeColor(Color color) =>
        color == Color.White ? Color.Black : Color.White;

    private void UpdateOccupancies(PieceBitboards pieces)
    {
        WhiteOccupancy = pieces.WhiteOccupancy;
        BlackOccupancy = pieces.BlackOccupancy;
        TotalOccupancy = pieces.TotalOccupancy;
    }

    private static void ValidateDisjointPieceBitboards(PieceBitboards pieces)
    {
        Span<ulong> bitboards = stackalloc ulong[]
        {
            pieces.WhitePawns,
            pieces.WhiteKnights,
            pieces.WhiteBishops,
            pieces.WhiteRooks,
            pieces.WhiteQueens,
            pieces.WhiteKing,
            pieces.BlackPawns,
            pieces.BlackKnights,
            pieces.BlackBishops,
            pieces.BlackRooks,
            pieces.BlackQueens,
            pieces.BlackKing
        };

        var occupied = 0UL;

        foreach (var bitboard in bitboards)
        {
            var overlap = occupied & bitboard;
            if (overlap != 0)
            {
                var square = new Square(BitOperations.TrailingZeroCount(overlap));
                throw new ArgumentException(
                    $"Piece bitboards overlap at square {square}.",
                    nameof(pieces));
            }

            occupied |= bitboard;
        }
    }
}
