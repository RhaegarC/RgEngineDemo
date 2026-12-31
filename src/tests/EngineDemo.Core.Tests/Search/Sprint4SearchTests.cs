using EngineDemo.Core.Board;
using EngineDemo.Core.Search;

namespace EngineDemo.Core.Tests.Search;

public sealed class Sprint4SearchTests
{
    [Fact]
    public void MoveOrdering_PutsCapturesAndPromotionsBeforeQuietMoves()
    {
        var quiet = new Move(Square.Parse("e2"), Square.Parse("e4"), flags: MoveFlags.DoublePawnPush);
        var capture = new Move(Square.Parse("e4"), Square.Parse("d5"), flags: MoveFlags.Capture);
        var promotion = new Move(Square.Parse("a7"), Square.Parse("a8"), PieceType.Queen);

        var ordered = SearchMoveOrdering.Order([quiet, capture, promotion], default);

        Assert.Equal(promotion, ordered[0]);
        Assert.Equal(capture, ordered[1]);
        Assert.Equal(quiet, ordered[2]);
    }

    [Fact]
    public void TranspositionTable_UsesFullKeyAndExactBound()
    {
        var position = PositionFactory.CreateStandardInitialPosition();
        var table = new TranspositionTable(1024);
        var move = new Move(Square.Parse("e2"), Square.Parse("e4"), flags: MoveFlags.DoublePawnPush);

        table.Store(position.Hash, depth: 4, score: 25, bound: TranspositionBound.Exact, move, halfmoveClock: 0);

        Assert.True(table.TryGet(position.Hash, depth: 4, halfmoveClock: 0, out var entry));
        Assert.Equal(move, entry.BestMove);
        Assert.Equal(25, entry.Score);
        Assert.Equal(TranspositionBound.Exact, entry.Bound);
    }

    [Fact]
    public void TranspositionTable_DoesNotReuseUnsafeHalfmoveContext()
    {
        var position = PositionFactory.CreateStandardInitialPosition();
        var table = new TranspositionTable(1024);
        table.Store(position.Hash, depth: 4, score: 25, bound: TranspositionBound.Exact,
            new Move(Square.Parse("e2"), Square.Parse("e4"), flags: MoveFlags.DoublePawnPush),
            halfmoveClock: 90);

        Assert.False(table.TryGet(position.Hash, depth: 4, halfmoveClock: 91, out _));
    }

    [Fact]
    public void Quiescence_CheckedPositionSearchesLegalEvades()
    {
        var position = FenParser.Parse("7k/8/8/8/8/8/6r1/K7 w - - 0 1");

        Span<Move> evasions = stackalloc Move[256];
        var evasionsCount = QuiescenceSearch.Search(position, -30000, 30000, 3, default, evasions);

        Assert.True(evasionsCount > 0);
    }

    [Fact]
    public void MateScore_NormalizesDistanceByPly()
    {
        Assert.Equal(29998, MateScoreNormalization.FromRoot(MateScoreNormalization.MateScore - 1, ply: 1));
        Assert.Equal(-29998, MateScoreNormalization.FromRoot(-29999, ply: 1));
    }

    [Fact]
    public void HashSize_IsBoundedAndClearRetainsCapacity()
    {
        var table = new TranspositionTable(1024);
        Assert.Throws<ArgumentOutOfRangeException>(() => table.Resize(0));
        table.Resize(2048);
        Assert.Equal(2048, table.Capacity);
        table.Store(1, 1, 10, TranspositionBound.Exact, null, 0);
        table.Clear();
        Assert.False(table.TryGet(1, 1, 0, out _));
    }
}
