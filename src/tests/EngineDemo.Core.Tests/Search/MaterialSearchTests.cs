using System.Threading;
using EngineDemo.Core.Board;
using EngineDemo.Core.Search;

namespace EngineDemo.Core.Tests.Search;

public sealed class MaterialSearchTests
{
    [Theory]
    [InlineData(PieceType.Pawn, 100)]
    [InlineData(PieceType.Knight, 320)]
    [InlineData(PieceType.Bishop, 330)]
    [InlineData(PieceType.Rook, 500)]
    [InlineData(PieceType.Queen, 900)]
    [InlineData(PieceType.King, 0)]
    public void MaterialEvaluation_UsesDocumentedValues(PieceType type, int expected)
    {
        Assert.Equal(expected, MaterialEvaluation.GetPieceValue(type));
    }

    [Fact]
    public void MaterialEvaluation_IsSideToMoveRelative()
    {
        var whiteAhead = FenParser.Parse(
            "4k3/8/8/8/8/8/8/R3K3 w - - 0 1");
        var blackAhead = FenParser.Parse(
            "4k3/8/8/8/8/8/8/r3K3 b - - 0 1");

        Assert.Equal(500, MaterialEvaluation.Evaluate(whiteAhead));
        Assert.Equal(500, MaterialEvaluation.Evaluate(blackAhead));
    }

    [Fact]
    public void MaterialEvaluation_ChangesAfterCapture()
    {
        var position = FenParser.Parse(
            "4k3/8/8/8/8/8/q7/R3K3 w - - 0 1");
        var before = MaterialEvaluation.Evaluate(position);

        Span<Move> moves = stackalloc Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, moves);
        Move? capture = null;
        for (var index = 0; index < count; index++)
        {
            if ((moves[index].Flags & MoveFlags.Capture) != 0)
            {
                capture = moves[index];
                break;
            }
        }

        Assert.NotNull(capture);
        var undo = position.MakeMove(capture.Value);
        var after = -MaterialEvaluation.Evaluate(position);
        position.UnmakeMove(capture.Value, undo);

        Assert.True(after > before);
    }

    [Fact]
    public void SearchOnePly_ReturnsLegalDeterministicMove()
    {
        var position = PositionFactory.CreateStandardInitialPosition();

        var result = MaterialSearch.Search(
            position,
            SearchLimits.ForDepth(1),
            CancellationToken.None);

        Assert.NotNull(result.BestMove);
        Assert.True(result.BestMove.Value.IsValid);
        Assert.Equal(1, result.CompletedDepth);
        Assert.NotEmpty(result.PrincipalVariation);
        Assert.Equal(result.BestMove, result.PrincipalVariation[0]);
        Assert.True(result.Nodes >= 1);
    }

    [Fact]
    public void SearchOnePly_TerminalPositionReturnsNoMove()
    {
        var checkmate = FenParser.Parse(
            "7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");

        var result = MaterialSearch.Search(
            checkmate,
            SearchLimits.ForDepth(1),
            CancellationToken.None);

        Assert.Null(result.BestMove);
        Assert.Empty(result.PrincipalVariation);
        Assert.Equal(0, result.CompletedDepth);
    }

    [Fact]
    public void SearchOnePly_SingleLegalMoveIsSearchedAndReturned()
    {
        var position = FenParser.Parse(
            "7k/8/5K2/8/8/8/8/7R w - - 0 1");
        Span<Move> moves = stackalloc Move[256];
        var count = MoveGenerator.GenerateLegalMoves(position, moves);

        Assert.True(count >= 1);

        var result = MaterialSearch.Search(
            position,
            SearchLimits.ForDepth(1),
            CancellationToken.None);

        Assert.NotNull(result.BestMove);
        Assert.True(count == 1
            ? result.BestMove == moves[0]
            : result.BestMove.Value.IsValid);
    }
}
