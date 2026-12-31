using EngineDemo.Core.Board;

namespace EngineDemo.Core.Tests.Board;

public sealed class MoveGeneratorTests
{
    [Fact]
    public void GeneratePseudoLegalMoves_InitialPositionHasTwentyDeterministicallyOrderedMoves()
    {
        var position = PositionFactory.CreateStandardInitialPosition();
        Move[] expected =
        [
            new Move(Square.Parse("a2"), Square.Parse("a3")),
            new Move(Square.Parse("a2"), Square.Parse("a4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("b2"), Square.Parse("b3")),
            new Move(Square.Parse("b2"), Square.Parse("b4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("c2"), Square.Parse("c3")),
            new Move(Square.Parse("c2"), Square.Parse("c4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("d2"), Square.Parse("d3")),
            new Move(Square.Parse("d2"), Square.Parse("d4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("e2"), Square.Parse("e3")),
            new Move(Square.Parse("e2"), Square.Parse("e4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("f2"), Square.Parse("f3")),
            new Move(Square.Parse("f2"), Square.Parse("f4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("g2"), Square.Parse("g3")),
            new Move(Square.Parse("g2"), Square.Parse("g4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("h2"), Square.Parse("h3")),
            new Move(Square.Parse("h2"), Square.Parse("h4"), flags: MoveFlags.DoublePawnPush),
            new Move(Square.Parse("b1"), Square.Parse("a3")),
            new Move(Square.Parse("b1"), Square.Parse("c3")),
            new Move(Square.Parse("g1"), Square.Parse("f3")),
            new Move(Square.Parse("g1"), Square.Parse("h3"))
        ];

        var first = Generate(position);
        var second = Generate(position);

        Assert.Equal(expected, first);
        Assert.Equal(first, second);
    }

    [Theory]
    [InlineData(PieceType.Knight)]
    [InlineData(PieceType.Bishop)]
    [InlineData(PieceType.Rook)]
    [InlineData(PieceType.Queen)]
    [InlineData(PieceType.King)]
    public void GeneratePseudoLegalMoves_NonPawnTargetsMatchAttackMasks(PieceType pieceType)
    {
        var from = Square.Parse("d4");
        var whiteKing = pieceType == PieceType.King ? from : Square.Parse("e1");
        var sourceMask = 1UL << from.Index;
        var pieces = pieceType switch
        {
            PieceType.Knight => new PieceBitboards(
                whiteKnights: sourceMask,
                whiteKing: 1UL << whiteKing.Index,
                blackKing: Mask("h8")),
            PieceType.Bishop => new PieceBitboards(
                whiteBishops: sourceMask,
                whiteKing: 1UL << whiteKing.Index,
                blackKing: Mask("h8")),
            PieceType.Rook => new PieceBitboards(
                whiteRooks: sourceMask,
                whiteKing: 1UL << whiteKing.Index,
                blackKing: Mask("h8")),
            PieceType.Queen => new PieceBitboards(
                whiteQueens: sourceMask,
                whiteKing: 1UL << whiteKing.Index,
                blackKing: Mask("h8")),
            PieceType.King => new PieceBitboards(
                whiteKing: sourceMask,
                blackKing: Mask("h8")),
            _ => throw new ArgumentOutOfRangeException(nameof(pieceType))
        };
        var position = new Position(pieces);
        var attacks = pieceType switch
        {
            PieceType.Knight => AttackGenerator.KnightAttacks(from),
            PieceType.Bishop => AttackGenerator.BishopAttacks(from, position.TotalOccupancy),
            PieceType.Rook => AttackGenerator.RookAttacks(from, position.TotalOccupancy),
            PieceType.Queen => AttackGenerator.QueenAttacks(from, position.TotalOccupancy),
            PieceType.King => AttackGenerator.KingAttacks(from),
            _ => throw new ArgumentOutOfRangeException(nameof(pieceType))
        };
        var expected = Bitboard.EnumerateSquares(
            attacks & ~position.WhiteOccupancy & ~position.Pieces.BlackKing).ToArray();
        var actual = Generate(position)
            .Where(move => move.From == from)
            .Select(move => move.To)
            .ToArray();

        Assert.Equal(expected, actual);
        Assert.All(actual, square => Assert.InRange(square.Index, 0, 63));
    }

    [Fact]
    public void GeneratePseudoLegalMoves_SlidersStopAtBlockersAndMarkCaptures()
    {
        var from = Square.Parse("d4");
        var position = new Position(
            new PieceBitboards(
                whiteKnights: Mask("d6"),
                whiteRooks: Mask("d4"),
                whiteKing: Mask("a1"),
                blackBishops: Mask("f4"),
                blackKing: Mask("h8")));

        var rookMoves = Generate(position)
            .Where(move => move.From == from)
            .ToArray();

        Assert.Equal(
            new[]
            {
                Square.Parse("d1"),
                Square.Parse("d2"),
                Square.Parse("d3"),
                Square.Parse("a4"),
                Square.Parse("b4"),
                Square.Parse("c4"),
                Square.Parse("e4"),
                Square.Parse("f4"),
                Square.Parse("d5")
            },
            rookMoves.Select(move => move.To));
        Assert.Equal(MoveFlags.Capture, Assert.Single(rookMoves, move => move.To == Square.Parse("f4")).Flags);
        Assert.All(rookMoves.Where(move => move.To != Square.Parse("f4")), move =>
            Assert.Equal(MoveFlags.None, move.Flags));
    }

    [Fact]
    public void GeneratePseudoLegalMoves_DoesNotCaptureTheOpposingKing()
    {
        var position = new Position(
            new PieceBitboards(
                whiteRooks: Mask("d4"),
                whiteKing: Mask("a1"),
                blackKing: Mask("d8")));

        var moves = Generate(position);

        Assert.Contains(moves, move => move.From == Square.Parse("d4") && move.To == Square.Parse("d7"));
        Assert.DoesNotContain(moves, move => move.To == Square.Parse("d8"));
    }

    [Fact]
    public void GeneratePseudoLegalMoves_PawnsRespectBlockersAndOmitPromotionMoves()
    {
        var position = new Position(
            new PieceBitboards(
                whitePawns: Mask("e2") | Mask("d4") | Mask("g7"),
                whiteKnights: Mask("e3"),
                whiteKing: Mask("a1"),
                blackBishops: Mask("e5"),
                blackRooks: Mask("c5") | Mask("h8"),
                blackKing: Mask("a8")));

        var moves = Generate(position);

        var d4Moves = moves.Where(move => move.From == Square.Parse("d4"));

        Assert.Equal(
            new[]
            {
                new Move(Square.Parse("d4"), Square.Parse("c5"), flags: MoveFlags.Capture),
                new Move(Square.Parse("d4"), Square.Parse("d5")),
                new Move(Square.Parse("d4"), Square.Parse("e5"), flags: MoveFlags.Capture)
            },
            d4Moves);
        Assert.DoesNotContain(moves, move => move.From == Square.Parse("e2"));
        Assert.Equal(
            new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight },
            moves.Where(move => move.From == Square.Parse("g7"))
                .Select(move => move.Promotion!.Value)
                .Distinct()
                .OrderByDescending(type => (int)type)
                .ToArray());
    }

    [Fact]
    public void GeneratePseudoLegalMoves_DoublePushRequiresBothSquaresToBeClear()
    {
        var position = new Position(
            new PieceBitboards(
                whitePawns: Mask("e2"),
                whiteKing: Mask("a1"),
                blackBishops: Mask("e4"),
                blackKing: Mask("h8")));

        var pawnMoves = Generate(position)
            .Where(move => move.From == Square.Parse("e2"))
            .ToArray();

        Assert.Equal(new[] { new Move(Square.Parse("e2"), Square.Parse("e3")) }, pawnMoves);
    }

    [Fact]
    public void GeneratePseudoLegalMoves_BlackPawnsMoveAndCaptureInDestinationOrder()
    {
        var position = new Position(
            new PieceBitboards(
                whiteRooks: Mask("c6"),
                whiteKing: Mask("a1"),
                blackPawns: Mask("d7"),
                blackKing: Mask("h8")),
            sideToMove: Color.Black);

        var pawnMoves = Generate(position)
            .Where(move => move.From == Square.Parse("d7"))
            .ToArray();

        Assert.Equal(
            new[]
            {
                new Move(Square.Parse("d7"), Square.Parse("d5"), flags: MoveFlags.DoublePawnPush),
                new Move(Square.Parse("d7"), Square.Parse("c6"), flags: MoveFlags.Capture),
                new Move(Square.Parse("d7"), Square.Parse("d6"))
            },
            pawnMoves);
    }

    [Fact]
    public void GeneratePseudoLegalMoves_ThrowsWhenDestinationSpanIsTooSmall()
    {
        var position = PositionFactory.CreateStandardInitialPosition();
        var tooSmall = new Move[1];

        Assert.Throws<ArgumentException>(() =>
            MoveGenerator.GeneratePseudoLegalMoves(position, tooSmall));
    }

    [Fact]
    public void GenerateLegalMoves_FiltersPinnedPieceMoves()
    {
        var position = new Position(
            new PieceBitboards(
                whiteRooks: Mask("e2"),
                whiteKing: Mask("e1"),
                blackRooks: Mask("e8"),
                blackKing: Mask("a8")));

        var moves = GenerateLegal(position);
        var rookMoves = moves.Where(move => move.From == Square.Parse("e2")).ToArray();

        Assert.Contains(rookMoves, move => move.To == Square.Parse("e3"));
        Assert.DoesNotContain(rookMoves, move => move.To == Square.Parse("d2"));
        Assert.DoesNotContain(rookMoves, move => move.To == Square.Parse("f2"));
    }

    [Fact]
    public void GenerateLegalMoves_KingMayNotMoveIntoAttack()
    {
        var position = new Position(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                blackRooks: Mask("e8"),
                blackKing: Mask("a8")));

        var moves = GenerateLegal(position);
        var kingMoves = moves.Where(move => move.From == Square.Parse("e1")).ToArray();

        Assert.DoesNotContain(kingMoves, move => move.To == Square.Parse("e2"));
        Assert.DoesNotContain(kingMoves, move => move.To == Square.Parse("e3"));
    }

    [Fact]
    public void GenerateLegalMoves_DoubleCheckAllowsOnlyKingMoves()
    {
        var position = new Position(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                blackRooks: Mask("e8") | Mask("h1"),
                blackKing: Mask("a8")));

        var moves = GenerateLegal(position);

        Assert.All(moves, move => Assert.Equal(Square.Parse("e1"), move.From));
    }

    [Fact]
    public void GenerateLegalMoves_CheckmateAndStalemateAreDistinct()
    {
        var checkmate = new Position(
            new PieceBitboards(
                whiteKing: Mask("f7"),
                whiteQueens: Mask("g7"),
                blackKing: Mask("h8")),
            sideToMove: Color.Black);

        var stalemate = new Position(
            new PieceBitboards(
                whiteKing: Mask("f7"),
                whiteQueens: Mask("g6"),
                blackKing: Mask("h8")),
            sideToMove: Color.Black);

        Assert.True(MoveGenerator.IsInCheck(checkmate));
        Assert.True(MoveGenerator.IsCheckmate(checkmate));
        Assert.False(MoveGenerator.IsStalemate(checkmate));
        Assert.Empty(GenerateLegal(checkmate));

        Assert.False(MoveGenerator.IsInCheck(stalemate));
        Assert.False(MoveGenerator.IsCheckmate(stalemate));
        Assert.True(MoveGenerator.IsStalemate(stalemate));
        Assert.Empty(GenerateLegal(stalemate));
    }

    [Fact]
    public void GenerateLegalMoves_RestoresPositionExactlyAfterCandidateTesting()
    {
        var position = new Position(
            new PieceBitboards(
                whiteRooks: Mask("e2"),
                whiteKing: Mask("e1"),
                blackRooks: Mask("e8"),
                blackKing: Mask("a8")),
            enPassantTarget: null,
            castlingRights: CastlingRights.None,
            halfmoveClock: 7,
            fullmoveNumber: 3);
        var beforePieces = position.Pieces;
        var beforeSide = position.SideToMove;
        var beforeCastlingRights = position.CastlingRights;
        var beforeEnPassant = position.EnPassantTarget;
        var beforeHalfmove = position.HalfmoveClock;
        var beforeFullmove = position.FullmoveNumber;
        var beforeHash = position.Hash;
        var beforeHistory = position.PositionHistory.ToArray();

        _ = GenerateLegal(position);

        Assert.Equal(beforePieces, position.Pieces);
        Assert.Equal(beforeSide, position.SideToMove);
        Assert.Equal(beforeCastlingRights, position.CastlingRights);
        Assert.Equal(beforeEnPassant, position.EnPassantTarget);
        Assert.Equal(beforeHalfmove, position.HalfmoveClock);
        Assert.Equal(beforeFullmove, position.FullmoveNumber);
        Assert.Equal(beforeHash, position.Hash);
        Assert.Equal(beforeHistory, position.PositionHistory);
        Assert.Equal(beforePieces.WhiteOccupancy, position.WhiteOccupancy);
        Assert.Equal(beforePieces.BlackOccupancy, position.BlackOccupancy);
        Assert.Equal(beforePieces.TotalOccupancy, position.TotalOccupancy);
    }

    [Theory]
    [InlineData(Color.White, "e1", "h1", "g1", CastlingRights.WhiteKingSide)]
    [InlineData(Color.White, "e1", "a1", "c1", CastlingRights.WhiteQueenSide)]
    [InlineData(Color.Black, "e8", "h8", "g8", CastlingRights.BlackKingSide)]
    [InlineData(Color.Black, "e8", "a8", "c8", CastlingRights.BlackQueenSide)]
    public void GenerateLegalMoves_GeneratesAvailableCastles(
        Color side,
        string kingSquare,
        string rookSquare,
        string kingDestination,
        CastlingRights right)
    {
        var king = Square.Parse(kingSquare);
        var rook = Square.Parse(rookSquare);
        var pieces = side == Color.White
            ? new PieceBitboards(
                whiteKing: 1UL << king.Index,
                whiteRooks: 1UL << rook.Index,
                blackKing: Mask("h8"))
            : new PieceBitboards(
                blackKing: 1UL << king.Index,
                blackRooks: 1UL << rook.Index,
                whiteKing: Mask("h1"));
        var position = new Position(pieces, sideToMove: side, castlingRights: right);
        var moveFlags = kingDestination == "g1" || kingDestination == "g8"
            ? MoveFlags.KingSideCastle
            : MoveFlags.QueenSideCastle;

        var moves = GenerateLegal(position);

        Assert.Contains(moves, move =>
            move.From == king
            && move.To == Square.Parse(kingDestination)
            && move.Flags == moveFlags);
    }

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(false, false, true, false)]
    public void GenerateLegalMoves_RejectsCastlingForMissingRightBlockingOrAttack(
        bool missingRight,
        bool blocked,
        bool startAndTransitAttacked,
        bool shouldCastle)
    {
        var pieces = new PieceBitboards(
            whiteKing: Mask("e1"),
            whiteRooks: Mask("h1"),
            blackRooks: blocked ? Mask("f1") | Mask("a8") : Mask("a8"),
            blackKing: Mask("h8"));
        var rights = missingRight ? CastlingRights.None : CastlingRights.WhiteKingSide;
        if (startAndTransitAttacked)
        {
            pieces = new PieceBitboards(
                whiteKing: Mask("e1"),
                whiteRooks: Mask("h1"),
                blackRooks: Mask("e8") | Mask("f8"),
                blackKing: Mask("h8"));
        }
        var position = new Position(pieces, castlingRights: rights);

        var canCastle = GenerateLegal(position).Any(move =>
            move.Flags == MoveFlags.KingSideCastle);

        Assert.Equal(shouldCastle, canCastle);
    }

    [Fact]
    public void GenerateLegalMoves_AttackedRookPathDoesNotPreventCastling()
    {
        var position = new Position(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                whiteRooks: Mask("h1"),
                blackRooks: Mask("h8"),
                blackKing: Mask("a8")),
            castlingRights: CastlingRights.WhiteKingSide);

        var moves = GenerateLegal(position);

        Assert.Contains(moves, move => move.Flags == MoveFlags.KingSideCastle);
    }

    [Theory]
    [InlineData(Color.White, "e5", "d5", "d6")]
    [InlineData(Color.Black, "d4", "e4", "e3")]
    public void GenerateLegalMoves_GeneratesEnPassantCapture(
        Color side,
        string pawnSquare,
        string enemyPawnSquare,
        string targetSquare)
    {
        var pawn = Square.Parse(pawnSquare);
        var enemyPawn = Square.Parse(enemyPawnSquare);
        var target = Square.Parse(targetSquare);
        var pieces = side == Color.White
            ? new PieceBitboards(
                whitePawns: 1UL << pawn.Index,
                whiteKing: Mask("e1"),
                blackPawns: 1UL << enemyPawn.Index,
                blackKing: Mask("e8"))
            : new PieceBitboards(
                blackPawns: 1UL << pawn.Index,
                blackKing: Mask("e8"),
                whitePawns: 1UL << enemyPawn.Index,
                whiteKing: Mask("e1"));
        var position = new Position(
            pieces,
            sideToMove: side,
            enPassantTarget: target);

        var moves = GenerateLegal(position);

        Assert.Contains(moves, move =>
            move.From == pawn
            && move.To == target
            && (move.Flags & MoveFlags.EnPassant) != 0);
    }

    [Fact]
    public void GenerateLegalMoves_DoesNotGenerateExpiredOrMissingEnPassantCapture()
    {
        var position = new Position(
            new PieceBitboards(
                whitePawns: Mask("e5"),
                whiteKing: Mask("e1"),
                blackPawns: Mask("d5"),
                blackKing: Mask("e8")),
            enPassantTarget: null);

        Assert.DoesNotContain(
            GenerateLegal(position),
            move => (move.Flags & MoveFlags.EnPassant) != 0);
    }

    [Fact]
    public void GenerateLegalMoves_RejectsDiscoveredCheckEnPassantCapture()
    {
        var position = new Position(
            new PieceBitboards(
                whitePawns: Mask("e5"),
                whiteKing: Mask("e1"),
                blackPawns: Mask("d5"),
                blackRooks: Mask("e8"),
                blackKing: Mask("h8")),
            enPassantTarget: Square.Parse("d6"));

        Assert.DoesNotContain(
            GenerateLegal(position),
            move => (move.Flags & MoveFlags.EnPassant) != 0);
    }

    [Fact]
    public void GeneratePseudoLegalMoves_RejectsNullPosition()
    {
        Assert.Throws<ArgumentNullException>(() =>
            MoveGenerator.GeneratePseudoLegalMoves(null!, new Move[1]));
    }

    [Fact]
    public void GenerateLegalMoves_RejectsNullPosition()
    {
        Assert.Throws<ArgumentNullException>(() =>
            MoveGenerator.GenerateLegalMoves(null!, new Move[256]));
    }

    [Theory]
    [InlineData(true, "a7", "a8", false)]
    [InlineData(true, "a7", "b8", true)]
    [InlineData(false, "a2", "a1", false)]
    [InlineData(false, "a2", "b1", true)]
    public void GeneratePseudoLegalMoves_GeneratesFourPromotions(
        bool white,
        string from,
        string to,
        bool capture)
    {
        var fromSquare = Square.Parse(from);
        var toSquare = Square.Parse(to);
        var pieces = white
            ? new PieceBitboards(
                whitePawns: 1UL << fromSquare.Index,
                whiteKing: Mask("e1"),
                blackKing: Mask("h8"),
                blackKnights: capture ? 1UL << toSquare.Index : 0UL)
            : new PieceBitboards(
                blackPawns: 1UL << fromSquare.Index,
                blackKing: Mask("e8"),
                whiteKing: Mask("h1"),
                whiteKnights: capture ? 1UL << toSquare.Index : 0UL);
        var position = new Position(pieces, sideToMove: white ? Color.White : Color.Black);
        var promotions = Generate(position)
            .Where(move => move.From == fromSquare && move.To == toSquare)
            .Select(move => move.Promotion)
            .ToArray();

        Assert.Contains(PieceType.Queen, promotions);
        Assert.Contains(PieceType.Rook, promotions);
        Assert.Contains(PieceType.Bishop, promotions);
        Assert.Contains(PieceType.Knight, promotions);
    }

    private static Move[] Generate(Position position)
    {
        var buffer = new Move[256];
        var count = MoveGenerator.GeneratePseudoLegalMoves(position, buffer);
        return buffer[..count];
    }

    private static Move[] GenerateLegal(Position position)
    {
        var buffer = new Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, buffer);
        return buffer[..count];
    }

    private static ulong Mask(string coordinate) => 1UL << Square.Parse(coordinate).Index;
}
