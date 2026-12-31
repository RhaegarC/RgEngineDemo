namespace EngineDemo.Core.Board;

public static class MoveGenerator
{
    public static int GenerateLegalMoves(Position position, Span<Move> destination)
    {
        ArgumentNullException.ThrowIfNull(position);

        Span<Move> pseudoLegalMoves = stackalloc Move[256];
        var pseudoLegalCount = GeneratePseudoLegalMoves(position, pseudoLegalMoves);
        var movingColor = position.SideToMove;
        var attackingColor = movingColor == Color.White ? Color.Black : Color.White;
        var legalMoveCount = 0;

        for (var index = 0; index < pseudoLegalCount; index++)
        {
            var move = pseudoLegalMoves[index];
            UndoState undoState;
            try
            {
                undoState = position.MakeMove(move);
            }
            catch (InvalidOperationException) when (
                (move.Flags & (MoveFlags.KingSideCastle | MoveFlags.QueenSideCastle)) != 0)
            {
                continue;
            }
            var king = movingColor == Color.White
                ? position.Pieces.WhiteKing
                : position.Pieces.BlackKing;
            var kingSquareIndex = System.Numerics.BitOperations.TrailingZeroCount(king);
            var leavesKingSafe = !AttackGenerator.IsSquareAttacked(
                position,
                new Square(kingSquareIndex),
                attackingColor);
            position.UnmakeMove(move, undoState);

            if (!leavesKingSafe)
            {
                continue;
            }

            if (legalMoveCount == destination.Length)
            {
                throw new ArgumentException("Destination span is too small for all legal moves.", nameof(destination));
            }

            destination[legalMoveCount++] = move;
        }

        return legalMoveCount;
    }

    public static bool IsInCheck(Position position)
    {
        ArgumentNullException.ThrowIfNull(position);

        var sideToMove = position.SideToMove;
        var king = sideToMove == Color.White ? position.Pieces.WhiteKing : position.Pieces.BlackKing;
        var attackingColor = sideToMove == Color.White ? Color.Black : Color.White;
        var kingSquare = new Square(System.Numerics.BitOperations.TrailingZeroCount(king));

        return AttackGenerator.IsSquareAttacked(position, kingSquare, attackingColor);
    }

    public static bool IsCheckmate(Position position)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (!IsInCheck(position))
        {
            return false;
        }

        Span<Move> legalMoves = stackalloc Move[256];
        return GenerateLegalMoves(position, legalMoves) == 0;
    }

    public static bool IsStalemate(Position position)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (IsInCheck(position))
        {
            return false;
        }

        Span<Move> legalMoves = stackalloc Move[256];
        return GenerateLegalMoves(position, legalMoves) == 0;
    }

    public static int GeneratePseudoLegalMoves(Position position, Span<Move> destination)
    {
        ArgumentNullException.ThrowIfNull(position);

        var color = position.SideToMove;
        var ownOccupancy = color == Color.White ? position.WhiteOccupancy : position.BlackOccupancy;
        var enemyOccupancy = color == Color.White ? position.BlackOccupancy : position.WhiteOccupancy;
        var enemyKing = color == Color.White ? position.Pieces.BlackKing : position.Pieces.WhiteKing;
        var forbiddenTargets = ownOccupancy | enemyKing;
        var pieces = position.Pieces;
        var occupied = position.TotalOccupancy;
        var moveCount = 0;

        GeneratePawnMoves(
            GetPawns(pieces, color),
            color,
            occupied,
            enemyOccupancy,
            GetPawns(pieces, color == Color.White ? Color.Black : Color.White),
            position.EnPassantTarget,
            enemyKing,
            destination,
            ref moveCount);

        GeneratePieceMoves(
            GetKnights(pieces, color),
            PieceType.Knight,
            enemyOccupancy,
            forbiddenTargets,
            occupied,
            destination,
            ref moveCount);
        GeneratePieceMoves(
            GetBishops(pieces, color),
            PieceType.Bishop,
            enemyOccupancy,
            forbiddenTargets,
            occupied,
            destination,
            ref moveCount);
        GeneratePieceMoves(
            GetRooks(pieces, color),
            PieceType.Rook,
            enemyOccupancy,
            forbiddenTargets,
            occupied,
            destination,
            ref moveCount);
        GeneratePieceMoves(
            GetQueens(pieces, color),
            PieceType.Queen,
            enemyOccupancy,
            forbiddenTargets,
            occupied,
            destination,
            ref moveCount);
        GeneratePieceMoves(
            GetKing(pieces, color),
            PieceType.King,
            enemyOccupancy,
            forbiddenTargets,
            occupied,
            destination,
            ref moveCount);
        GenerateCastlingMoves(position, destination, ref moveCount);

        return moveCount;
    }

    private static void GeneratePawnMoves(
        ulong pawns,
        Color color,
        ulong occupied,
        ulong enemyOccupancy,
        ulong enemyPawns,
        Square? enPassantTarget,
        ulong enemyKing,
        Span<Move> destination,
        ref int moveCount)
    {
        var direction = color == Color.White ? 8 : -8;
        var startingRank = color == Color.White ? 1 : 6;
        var promotionRank = color == Color.White ? 7 : 0;

        while (pawns != 0)
        {
            var fromIndex = System.Numerics.BitOperations.TrailingZeroCount(pawns);
            var from = new Square(fromIndex);
            pawns &= pawns - 1;

            var targets = AttackGenerator.PawnAttacks(color, from)
                & enemyOccupancy
                & ~enemyKing;
            var singlePushIndex = fromIndex + direction;
            if ((uint)singlePushIndex < 64)
            {
                var singlePushMask = 1UL << singlePushIndex;
                if ((occupied & singlePushMask) == 0
                    && singlePushIndex / 8 != promotionRank)
                {
                    targets |= singlePushMask;

                    var doublePushIndex = singlePushIndex + direction;
                    if (from.Rank == startingRank
                        && (uint)doublePushIndex < 64
                        && doublePushIndex / 8 != promotionRank
                        && (occupied & (1UL << doublePushIndex)) == 0)
                    {
                        targets |= 1UL << doublePushIndex;
                    }
                }
            }

            while (targets != 0)
            {
                var toIndex = System.Numerics.BitOperations.TrailingZeroCount(targets);
                var toMask = 1UL << toIndex;
                targets &= targets - 1;

                var flags = (enemyOccupancy & toMask) != 0
                    ? MoveFlags.Capture
                    : Math.Abs(toIndex - fromIndex) == 16
                        ? MoveFlags.DoublePawnPush
                        : MoveFlags.None;
                var targetSquare = new Square(toIndex);
                if (toIndex / 8 == promotionRank)
                {
                    AddPromotionMoves(destination, ref moveCount, from, targetSquare, flags);
                }
                else
                {
                    AddMove(destination, ref moveCount, new Move(from, targetSquare, flags: flags));
                }
            }

            if (singlePushIndex < 64
                && singlePushIndex / 8 == promotionRank)
            {
                var targetMask = 1UL << singlePushIndex;
                if ((occupied & targetMask) == 0)
                {
                    AddPromotionMoves(
                        destination,
                        ref moveCount,
                        from,
                        new Square(singlePushIndex),
                        MoveFlags.None);
                }
            }

            if (enPassantTarget is { } target
                && ((AttackGenerator.PawnAttacks(color, from) & (1UL << target.Index)) != 0))
            {
                var capturedIndex = target.Index - direction;
                if ((uint)capturedIndex < 64
                    && (enemyPawns & (1UL << capturedIndex)) != 0)
                {
                    AddMove(
                        destination,
                        ref moveCount,
                        new Move(from, target, flags: MoveFlags.Capture | MoveFlags.EnPassant));
                }
            }
        }
    }

    private static void GeneratePieceMoves(
        ulong pieces,
        PieceType pieceType,
        ulong enemyOccupancy,
        ulong forbiddenTargets,
        ulong occupied,
        Span<Move> destination,
        ref int moveCount)
    {
        while (pieces != 0)
        {
            var fromIndex = System.Numerics.BitOperations.TrailingZeroCount(pieces);
            var from = new Square(fromIndex);
            pieces &= pieces - 1;

            var attacks = pieceType switch
            {
                PieceType.Knight => AttackGenerator.KnightAttacks(from),
                PieceType.Bishop => AttackGenerator.BishopAttacks(from, occupied),
                PieceType.Rook => AttackGenerator.RookAttacks(from, occupied),
                PieceType.Queen => AttackGenerator.QueenAttacks(from, occupied),
                PieceType.King => AttackGenerator.KingAttacks(from),
                _ => throw new ArgumentOutOfRangeException(nameof(pieceType), pieceType, "Piece type is not supported.")
            };
            var targets = attacks & ~forbiddenTargets;
            while (targets != 0)
            {
                var toIndex = System.Numerics.BitOperations.TrailingZeroCount(targets);
                var toMask = 1UL << toIndex;
                targets &= targets - 1;
                var flags = (enemyOccupancy & toMask) != 0 ? MoveFlags.Capture : MoveFlags.None;
                AddMove(destination, ref moveCount, new Move(from, new Square(toIndex), flags: flags));
            }
        }
    }

    private static void GenerateCastlingMoves(
        Position position,
        Span<Move> destination,
        ref int moveCount)
    {
        var color = position.SideToMove;
        var kingSquare = color == Color.White ? Square.Parse("e1") : Square.Parse("e8");
        var king = color == Color.White ? position.Pieces.WhiteKing : position.Pieces.BlackKing;
        var rooks = color == Color.White ? position.Pieces.WhiteRooks : position.Pieces.BlackRooks;
        var occupied = position.TotalOccupancy;

        if (!Bitboard.IsSet(king, kingSquare))
        {
            return;
        }

        if (color == Color.White)
        {
            AddCastle(
                position.CastlingRights,
                CastlingRights.WhiteKingSide,
                rooks,
                Square.Parse("h1"),
                1UL << 5 | 1UL << 6,
                kingSquare,
                Square.Parse("g1"),
                MoveFlags.KingSideCastle,
                occupied,
                destination,
                ref moveCount);
            AddCastle(
                position.CastlingRights,
                CastlingRights.WhiteQueenSide,
                rooks,
                Square.Parse("a1"),
                1UL << 1 | 1UL << 2 | 1UL << 3,
                kingSquare,
                Square.Parse("c1"),
                MoveFlags.QueenSideCastle,
                occupied,
                destination,
                ref moveCount);
        }
        else
        {
            AddCastle(
                position.CastlingRights,
                CastlingRights.BlackKingSide,
                rooks,
                Square.Parse("h8"),
                1UL << 61 | 1UL << 62,
                kingSquare,
                Square.Parse("g8"),
                MoveFlags.KingSideCastle,
                occupied,
                destination,
                ref moveCount);
            AddCastle(
                position.CastlingRights,
                CastlingRights.BlackQueenSide,
                rooks,
                Square.Parse("a8"),
                1UL << 57 | 1UL << 58 | 1UL << 59,
                kingSquare,
                Square.Parse("c8"),
                MoveFlags.QueenSideCastle,
                occupied,
                destination,
                ref moveCount);
        }
    }

    private static void AddCastle(
        CastlingRights rights,
        CastlingRights requiredRight,
        ulong rooks,
        Square rookSquare,
        ulong emptySquares,
        Square kingSquare,
        Square kingDestination,
        MoveFlags flags,
        ulong occupied,
        Span<Move> destination,
        ref int moveCount)
    {
        if ((rights & requiredRight) == requiredRight
            && Bitboard.IsSet(rooks, rookSquare)
            && (occupied & emptySquares) == 0)
        {
            AddMove(destination, ref moveCount, new Move(kingSquare, kingDestination, flags: flags));
        }
    }

    private static void AddPromotionMoves(
        Span<Move> destination,
        ref int moveCount,
        Square from,
        Square to,
        MoveFlags flags)
    {
        AddMove(destination, ref moveCount, new Move(from, to, PieceType.Queen, flags));
        AddMove(destination, ref moveCount, new Move(from, to, PieceType.Rook, flags));
        AddMove(destination, ref moveCount, new Move(from, to, PieceType.Bishop, flags));
        AddMove(destination, ref moveCount, new Move(from, to, PieceType.Knight, flags));
    }

    private static void AddMove(Span<Move> destination, ref int moveCount, Move move)
    {
        if (moveCount == destination.Length)
        {
            throw new ArgumentException("Destination span is too small for all pseudo-legal moves.", nameof(destination));
        }

        destination[moveCount++] = move;
    }

    private static ulong GetPawns(PieceBitboards pieces, Color color) =>
        color == Color.White ? pieces.WhitePawns : pieces.BlackPawns;

    private static ulong GetKnights(PieceBitboards pieces, Color color) =>
        color == Color.White ? pieces.WhiteKnights : pieces.BlackKnights;

    private static ulong GetBishops(PieceBitboards pieces, Color color) =>
        color == Color.White ? pieces.WhiteBishops : pieces.BlackBishops;

    private static ulong GetRooks(PieceBitboards pieces, Color color) =>
        color == Color.White ? pieces.WhiteRooks : pieces.BlackRooks;

    private static ulong GetQueens(PieceBitboards pieces, Color color) =>
        color == Color.White ? pieces.WhiteQueens : pieces.BlackQueens;

    private static ulong GetKing(PieceBitboards pieces, Color color) =>
        color == Color.White ? pieces.WhiteKing : pieces.BlackKing;
}
