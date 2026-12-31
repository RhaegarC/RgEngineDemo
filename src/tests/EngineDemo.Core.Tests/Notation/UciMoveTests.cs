using EngineDemo.Core.Board;
using EngineDemo.Core.Notation;

namespace EngineDemo.Core.Tests.Notation;

public sealed class UciMoveTests
{
    [Fact]
    public void ParseMove_MatchesGeneratedLegalMove()
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        var move = UciMove.Parse(position, "e2e4");

        Assert.Equal(Square.Parse("e2"), move.From);
        Assert.Equal(Square.Parse("e4"), move.To);
        Assert.Equal(MoveFlags.DoublePawnPush, move.Flags);
        Assert.Null(move.Promotion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("e2")]
    [InlineData("e2e4x")]
    [InlineData("E2e4")]
    [InlineData("e2e5")]
    [InlineData("e7e8q")]
    [InlineData("e7e8=Q")]
    [InlineData("e7e8k")]
    public void ParseMove_RejectsInvalidOrIllegalCoordinates(string text)
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        Assert.ThrowsAny<ArgumentException>(() => UciMove.Parse(position, text));
    }

    [Theory]
    [InlineData(PieceType.Queen, "q")]
    [InlineData(PieceType.Rook, "r")]
    [InlineData(PieceType.Bishop, "b")]
    [InlineData(PieceType.Knight, "n")]
    public void FormatAndParse_PromotionRoundTrips(PieceType promotion, string suffix)
    {
        var position = new Position(
            new PieceBitboards(
                whitePawns: 1UL << Square.Parse("a7").Index,
                whiteKing: SquareMask("e1"),
                blackKing: SquareMask("h8")));
        var legalMoves = GenerateLegal(position);
        var move = Assert.Single(legalMoves, candidate =>
            candidate.From == Square.Parse("a7")
            && candidate.To == Square.Parse("a8")
            && candidate.Promotion == promotion);

        var text = UciMove.Format(move);

        Assert.Equal($"a7a8{suffix}", text);
        Assert.Equal(move, UciMove.Parse(position, text));
    }

    [Fact]
    public void FormatMove_UsesCoordinateNotationForOrdinaryAndCastlingMoves()
    {
        var ordinary = new Move(Square.Parse("e2"), Square.Parse("e4"), flags: MoveFlags.DoublePawnPush);
        var castle = new Move(Square.Parse("e1"), Square.Parse("g1"), flags: MoveFlags.KingSideCastle);

        Assert.Equal("e2e4", UciMove.Format(ordinary));
        Assert.Equal("e1g1", UciMove.Format(castle));
    }

    private static Move[] GenerateLegal(Position position)
    {
        var buffer = new Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, buffer);
        return buffer[..count];
    }

    private static ulong SquareMask(string coordinate) =>
        1UL << Square.Parse(coordinate).Index;
}
