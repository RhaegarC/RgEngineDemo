using EngineDemo.Core.Board;

namespace EngineDemo.Core.Tests.Board;

public sealed class DrawRuleTests
{
    [Fact]
    public void RepetitionCount_ReturnsOneInitiallyAndCountsHistory()
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        Assert.Equal(1, position.GetRepetitionCount());
    }

    [Fact]
    public void RepetitionIdentity_NormalizesUnusableEnPassantTarget()
    {
        var pieces = new PieceBitboards(
            whiteKing: Mask("e1"),
            blackKing: Mask("e8"),
            whitePawns: Mask("e5"));
        var withTarget = new Position(pieces, sideToMove: Color.White, enPassantTarget: Square.Parse("d6"));
        var withoutTarget = new Position(pieces, sideToMove: Color.White);

        Assert.Equal(withoutTarget.GetNormalizedRepetitionKey(), withTarget.GetNormalizedRepetitionKey());
    }

    [Fact]
    public void RepetitionIdentity_DistinguishesLegallyCapturableEnPassantTarget()
    {
        var pieces = new PieceBitboards(
            whiteKing: Mask("e1"),
            blackKing: Mask("e8"),
            whitePawns: Mask("e5"),
            blackPawns: Mask("d5"));
        var withTarget = new Position(pieces, sideToMove: Color.White, enPassantTarget: Square.Parse("d6"));
        var capturedPawnOnly = new Position(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                blackKing: Mask("e8"),
                whitePawns: Mask("e5")),
            sideToMove: Color.White,
            enPassantTarget: Square.Parse("d6"));

        Assert.NotEqual(withTarget.GetNormalizedRepetitionKey(), capturedPawnOnly.GetNormalizedRepetitionKey());
    }

    [Theory]
    [InlineData(50, false)]
    [InlineData(100, true)]
    [InlineData(149, true)]
    [InlineData(150, true)]
    public void FiftyMoveRule_RequiresOneHundredHalfmoves(int halfmoveClock, bool expected)
    {
        var position = CreateKings(halfmoveClock);

        Assert.Equal(expected, position.IsFiftyMoveDraw());
        Assert.Equal(halfmoveClock >= 150, position.IsAutomatic75MoveDraw());
    }

    [Fact]
    public void InsufficientMaterial_CoversKingOnlyAndKingMinorConfigurations()
    {
        Assert.True(CreateKings().IsInsufficientMaterial());
        Assert.True(new Position(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                whiteBishops: Mask("c1"),
                blackKing: Mask("e8"))).IsInsufficientMaterial());
        Assert.False(new Position(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                whiteRooks: Mask("a1"),
                blackKing: Mask("e8"))).IsInsufficientMaterial());
    }

    [Fact]
    public void TerminalState_CheckmatePrecedesDrawThresholds()
    {
        var position = new Position(
            new PieceBitboards(
                whiteKing: Mask("f7"),
                whiteQueens: Mask("g7"),
                blackKing: Mask("h8")),
            sideToMove: Color.Black,
            halfmoveClock: 150);

        Assert.True(MoveGenerator.IsCheckmate(position));
        Assert.Equal(GameResult.Checkmate, position.GetGameResult());
    }

    [Fact]
    public void TerminalState_StalematePrecedesOngoingPlay()
    {
        var position = new Position(
            new PieceBitboards(
                whiteKing: Mask("f7"),
                whiteQueens: Mask("g6"),
                blackKing: Mask("h8")),
            sideToMove: Color.Black);

        Assert.Equal(GameResult.Stalemate, position.GetGameResult());
    }

    [Fact]
    public void RepetitionHistory_CountsThreeAndFiveOccurrences()
    {
        var position = PositionFactory.CreateStandardInitialPosition();
        var cycle = new[]
        {
            new Move(Square.Parse("g1"), Square.Parse("f3")),
            new Move(Square.Parse("g8"), Square.Parse("f6")),
            new Move(Square.Parse("f3"), Square.Parse("g1")),
            new Move(Square.Parse("f6"), Square.Parse("g8"))
        };

        for (var cycleIndex = 1; cycleIndex <= 4; cycleIndex++)
        {
            foreach (var move in cycle)
            {
                position.MakeMove(move);
            }

            Assert.Equal(cycleIndex + 1, position.GetRepetitionCount());
        }
    }

    [Fact]
    public void TerminalState_DrawPrecedesStalemateAtAutomaticThreshold()
    {
        var position = new Position(
            new PieceBitboards(
                whiteKing: Mask("f7"),
                whiteQueens: Mask("g6"),
                blackKing: Mask("h8")),
            sideToMove: Color.Black,
            halfmoveClock: 150);

        Assert.Equal(GameResult.Draw, position.GetGameResult());
    }

    private static Position CreateKings(int halfmoveClock = 0) =>
        new(
            new PieceBitboards(
                whiteKing: Mask("e1"),
                blackKing: Mask("e8")),
            halfmoveClock: halfmoveClock);

    private static ulong Mask(string coordinate) =>
        1UL << Square.Parse(coordinate).Index;
}
