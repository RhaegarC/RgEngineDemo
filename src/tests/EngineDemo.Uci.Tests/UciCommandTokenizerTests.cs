using EngineDemo.Uci;
using EngineDemo.Core.Search;

namespace EngineDemo.Uci.Tests;

/// <summary>Tests UCI command tokenization and argument boundaries.</summary>
public sealed class UciCommandTokenizerTests
{
    /// <summary>Whitespace around and between tokens is normalized.</summary>
    [Theory]
    [InlineData("  go   depth  4  ", "go", "depth", "4")]
    [InlineData("\tposition\tstartpos moves e2e4\n", "position", "startpos", "moves", "e2e4")]
    public void Parse_NormalizesWhitespace(string line, string command, params string[] arguments)
    {
        var parsed = UciCommandTokenizer.Parse(line);

        Assert.NotNull(parsed);
        Assert.Equal(command, parsed.Command);
        Assert.Equal(arguments, parsed.Arguments);
    }

    /// <summary>Blank input does not produce a command.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(" \t  ")]
    public void Parse_BlankLineReturnsNull(string line)
    {
        Assert.Null(UciCommandTokenizer.Parse(line));
    }

    /// <summary>Position parsing keeps all six FEN fields separate from moves.</summary>
    [Fact]
    public void ParsePositionArguments_PreservesFenAndMoveSections()
    {
        var command = UciCommandTokenizer.Parse(
            "position fen rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1 moves e7e5 g1f3")!;

        var parsed = UciPositionArguments.Parse(command.Arguments);

        Assert.True(parsed.IsFen);
        Assert.Equal(
            ["rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR", "b", "KQkq", "-", "0", "1"],
            parsed.FenFields);
        Assert.Equal(["e7e5", "g1f3"], parsed.Moves);
    }

    /// <summary>Position parsing preserves optional start-position moves.</summary>
    [Fact]
    public void ParsePositionArguments_PreservesStartPositionMoves()
    {
        var command = UciCommandTokenizer.Parse("position startpos moves e2e4 e7e5")!;

        var parsed = UciPositionArguments.Parse(command.Arguments);

        Assert.False(parsed.IsFen);
        Assert.Empty(parsed.FenFields);
        Assert.Equal(["e2e4", "e7e5"], parsed.Moves);
    }

    /// <summary>Position parsing rejects incomplete FEN field sections.</summary>
    [Fact]
    public void ParsePositionArguments_RejectsIncompleteFen()
    {
        Assert.Throws<FormatException>(() =>
            UciPositionArguments.Parse(["fen", "board", "w", "-", "-", "0"]));
    }

    /// <summary>Position parsing rejects trailing tokens without a moves delimiter.</summary>
    [Fact]
    public void ParsePositionArguments_RejectsUnexpectedTrailingTokens()
    {
        Assert.Throws<FormatException>(() =>
            UciPositionArguments.Parse(["startpos", "e2e4"]));
    }

    /// <summary>Go parsing preserves every token after the command as arguments.</summary>
    [Fact]
    public void ParseGoArguments_PreservesRemainder()
    {
        var command = UciCommandTokenizer.Parse("go wtime 300000 btime 290000 winc 200 searchmoves e2e4 d2d4")!;

        var parsed = UciGoArguments.Parse(command.Arguments);

        Assert.Equal(
            ["wtime", "300000", "btime", "290000", "winc", "200", "searchmoves", "e2e4", "d2d4"],
            parsed.Arguments);
    }

    [Theory]
    [InlineData("depth 8", SearchLimitType.Depth, 8)]
    [InlineData("movetime 250", SearchLimitType.MoveTime, 250)]
    public void ParseGoLimitArguments_ReturnsSupportedLimit(
        string text,
        SearchLimitType expectedType,
        int expectedValue)
    {
        var command = UciCommandTokenizer.Parse("go " + text)!;
        var parsed = UciGoArguments.Parse(command.Arguments);
        var limits = parsed.ParseSearchLimits();

        Assert.Equal(expectedType, limits.Type);
        if (expectedType == SearchLimitType.Depth)
        {
            Assert.Equal(expectedValue, limits.Depth);
        }
        else
        {
            Assert.Equal(TimeSpan.FromMilliseconds(expectedValue), limits.MoveTime);
        }
    }

    [Fact]
    public void ParseGoLimitArguments_ReturnsInfiniteLimit()
    {
        var command = UciCommandTokenizer.Parse("go infinite")!;
        var limits = UciGoArguments.Parse(command.Arguments).ParseSearchLimits();

        Assert.True(limits.IsInfinite);
        Assert.Equal(SearchLimitType.Infinite, limits.Type);
    }

    [Theory]
    [InlineData("")]
    [InlineData("depth")]
    [InlineData("depth 0")]
    [InlineData("movetime")]
    [InlineData("movetime nope")]
    [InlineData("depth 4 infinite")]
    [InlineData("infinite movetime 100")]
    [InlineData("nodes 10")]
    public void ParseGoLimitArguments_RejectsMalformedOrUnsupportedLimits(string text)
    {
        var command = UciCommandTokenizer.Parse(
            text.Length == 0 ? "go" : "go " + text)!;

        Assert.Throws<FormatException>(() =>
            UciGoArguments.Parse(command.Arguments).ParseSearchLimits());
    }

    /// <summary>Setoption parsing separates an optional value from the option name.</summary>
    [Fact]
    public void ParseSetOptionArguments_PreservesNameAndValue()
    {
        var parsed = UciSetOptionArguments.Parse(
            ["name", "Clear", "Book", "value", "false"]);

        Assert.Equal("Clear Book", parsed.Name);
        Assert.Equal("false", parsed.Value);
    }

    /// <summary>Name-only setoption syntax is valid and has no value.</summary>
    [Fact]
    public void ParseSetOptionArguments_AllowsMissingValue()
    {
        var parsed = UciSetOptionArguments.Parse(["name", "Hash"]);

        Assert.Equal("Hash", parsed.Name);
        Assert.Null(parsed.Value);
    }

    /// <summary>Malformed setoption forms are rejected explicitly.</summary>
    [Theory]
    [InlineData()]
    [InlineData("value", "16")]
    [InlineData("name")]
    [InlineData("name", "Hash", "value")]
    public void ParseSetOptionArguments_RejectsMalformedSyntax(params string[] arguments)
    {
        Assert.Throws<FormatException>(() =>
            UciSetOptionArguments.Parse(arguments));
    }
}
