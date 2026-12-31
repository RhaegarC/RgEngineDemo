using EngineDemo.Uci;
using EngineDemo.Core.Board;

namespace EngineDemo.Uci.Tests;

/// <summary>Tests UCI handshake and readiness responses.</summary>
public sealed class UciProtocolTests
{
    [Fact]
    public void Handle_HashResizeAndClearAreAccepted()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("setoption name Hash value 32")!);
        handler.Handle(UciCommandTokenizer.Parse("setoption name Clear Hash")!);

        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
    }
    /// <summary>Stop after a finite search emits exactly one legal bestmove.</summary>
    [Fact]
    public async Task Handle_StopAfterDepthSearchEmitsOneTerminalBestmove()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("go depth 1")!);
        await handler.WaitForActiveSearchAsync();
        handler.Handle(UciCommandTokenizer.Parse("stop")!);

        var lines = protocol.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(lines, line => line.StartsWith("info depth ", StringComparison.Ordinal));
        Assert.Single(lines, line => line.StartsWith("bestmove ", StringComparison.Ordinal));
    }

    /// <summary>Stop cancels an infinite search and emits one fallback bestmove.</summary>
    [Fact]
    public void Handle_StopInfiniteSearchEmitsOneFallbackBestmove()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("go infinite")!);
        handler.Handle(UciCommandTokenizer.Parse("stop")!);
        handler.Handle(UciCommandTokenizer.Parse("stop")!);

        var lines = protocol.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines);
        Assert.StartsWith("bestmove ", lines[0], StringComparison.Ordinal);
        Assert.Equal(string.Empty, diagnostics.ToString());
    }

    /// <summary>Stop is idempotent and emits at most one bestmove for an active search.</summary>
    [Fact]
    public void Handle_StopIsIdempotentWithoutSearch()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("stop")!);
        handler.Handle(UciCommandTokenizer.Parse("stop")!);

        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
    }

    /// <summary>Replacement position cancels abandoned work and suppresses stale bestmove output.</summary>
    [Fact]
    public void Handle_PositionReplacementSuppressesNoStaleOutput()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("position startpos moves e2e4")!);
        handler.Handle(UciCommandTokenizer.Parse("ucinewgame")!);

        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
        Assert.Equal(
            FenSerializer.Serialize(PositionFactory.CreateStandardInitialPosition()),
            FenSerializer.Serialize(handler.CurrentPosition));
    }
    /// <summary>Malformed go limits are diagnosed without protocol output or state changes.</summary>
    [Theory]
    [InlineData("go")]
    [InlineData("go depth 0")]
    [InlineData("go depth 4 infinite")]
    [InlineData("go nodes 10")]
    public void Handle_GoMalformedLimitWritesDiagnosticOnly(string text)
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);
        var originalFen = FenSerializer.Serialize(handler.CurrentPosition);

        handler.Handle(UciCommandTokenizer.Parse(text)!);

        Assert.Equal(originalFen, FenSerializer.Serialize(handler.CurrentPosition));
        Assert.NotEqual(string.Empty, diagnostics.ToString());
        Assert.Equal(string.Empty, protocol.ToString());
    }
    /// <summary>An unknown option is diagnosed on stderr and leaves the position unchanged.</summary>
    [Fact]
    public void Handle_SetOptionUnknownNamePreservesEngineState()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);
        handler.Handle(UciCommandTokenizer.Parse("position startpos moves e2e4")!);
        var originalFen = FenSerializer.Serialize(handler.CurrentPosition);

        handler.Handle(UciCommandTokenizer.Parse("setoption name UnknownOption value 16")!);

        Assert.Equal(originalFen, FenSerializer.Serialize(handler.CurrentPosition));
        Assert.Contains("Unknown option", diagnostics.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, protocol.ToString());
    }

    /// <summary>Missing setoption names are diagnosed without changing engine state.</summary>
    [Fact]
    public void Handle_SetOptionMissingNameWritesDiagnostic()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("setoption value 16")!);

        Assert.Contains("name", diagnostics.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, protocol.ToString());
    }

    /// <summary>A value marker without a value is malformed.</summary>
    [Fact]
    public void Handle_SetOptionMissingValueWritesDiagnostic()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("setoption name Hash value")!);

        Assert.Contains("value", diagnostics.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, protocol.ToString());
    }

    private static Position GetCurrentPosition(UciProtocol handler)
    {
        return handler.CurrentPosition;
    }

    /// <summary>Start position and a legal move sequence replace the active position.</summary>
    [Fact]
    public void Handle_PositionStartposWithMovesUpdatesActivePosition()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("position startpos moves e2e4 e7e5 g1f3")!);

        var position = GetCurrentPosition(handler);
        Assert.Equal(Color.Black, position.SideToMove);
        Assert.Equal("rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 2",
            FenSerializer.Serialize(position));
        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
    }

    /// <summary>A six-field FEN position is accepted without moves.</summary>
    [Fact]
    public void Handle_PositionFenUpdatesActivePosition()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse(
            "position fen 8/8/8/8/8/8/1k6/K7 b - - 7 19")!);

        var position = GetCurrentPosition(handler);
        Assert.Equal(Color.Black, position.SideToMove);
        Assert.Equal(7, position.HalfmoveClock);
        Assert.Equal(19, position.FullmoveNumber);
        Assert.Equal("8/8/8/8/8/8/1k6/K7 b - - 7 19",
            FenSerializer.Serialize(position));
        Assert.Equal(string.Empty, diagnostics.ToString());
    }

    /// <summary>An invalid move sequence never partially replaces the prior position.</summary>
    [Fact]
    public void Handle_PositionInvalidMoveSequencePreservesPriorPosition()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("position startpos")!);
        var originalFen = FenSerializer.Serialize(GetCurrentPosition(handler));

        handler.Handle(UciCommandTokenizer.Parse("position startpos moves e2e4 e2e5")!);

        Assert.Equal(originalFen, FenSerializer.Serialize(GetCurrentPosition(handler)));
        Assert.Contains("not legal", diagnostics.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, protocol.ToString());
    }

    /// <summary>Malformed FEN is diagnosed and leaves the prior position unchanged.</summary>
    [Fact]
    public void Handle_PositionMalformedFenPreservesPriorPosition()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("position startpos")!);
        var originalFen = FenSerializer.Serialize(GetCurrentPosition(handler));

        handler.Handle(UciCommandTokenizer.Parse(
            "position fen not-a-fen w - - 0 1")!);

        Assert.Equal(originalFen, FenSerializer.Serialize(GetCurrentPosition(handler)));
        Assert.Contains("Invalid FEN", diagnostics.ToString(), StringComparison.Ordinal);
        Assert.Equal(string.Empty, protocol.ToString());
    }

    /// <summary>Ucinewgame resets position and game state to the standard initial position.</summary>
    [Fact]
    public void Handle_UcinewgameResetsCurrentPosition()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        handler.Handle(UciCommandTokenizer.Parse("position startpos moves e2e4")!);
        handler.Handle(UciCommandTokenizer.Parse("ucinewgame")!);

        Assert.Equal(
            FenSerializer.Serialize(PositionFactory.CreateStandardInitialPosition()),
            FenSerializer.Serialize(GetCurrentPosition(handler)));
        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
    }

    /// <summary>Handshake emits identity followed by exactly one uciok.</summary>
    [Fact]
    public void Run_UciCommandEmitsExactHandshakeOutput()
    {
        using var input = new StringReader("uci\n");
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var handler = new UciProtocol(output);

        UciTransport.Run(input, output, handler.Handle);

        Assert.Equal(
            string.Join(Environment.NewLine,
                "id name RgChess",
                "id author Rhaegar Cheng",
                "option name Hash type spin default 16 min 1 max 256",
                "option name Clear Hash type button",
                "uciok") + Environment.NewLine,
            protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
    }

    /// <summary>Repeated handshake commands each produce one complete response.</summary>
    [Fact]
    public void Run_RepeatedUciCommandsEmitOneCompletionPerCommand()
    {
        using var input = new StringReader("uci\nuci\n");
        using var protocol = new StringWriter();
        var output = new UciOutput(protocol, TextWriter.Null);
        var handler = new UciProtocol(output);

        UciTransport.Run(input, output, handler.Handle);

        Assert.Equal(2, protocol.ToString().Split("uciok", StringSplitOptions.None).Length - 1);
    }

    /// <summary>Readiness responds without canceling an active search task.</summary>
    [Fact]
    public async Task Run_IsReadyRespondsWithoutCancelingAnActiveSearchTask()
    {
        using var input = new StringReader("go infinite\nisready\n");
        using var protocol = new StringWriter();
        var output = new UciOutput(protocol, TextWriter.Null);
        var handler = new UciProtocol(output);
        using var cancellation = new CancellationTokenSource();
        var searchStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? activeSearch = null;

        try
        {
            UciTransport.Run(input, output, command =>
            {
                if (command.Command == "go")
                {
                    activeSearch = Task.Run(async () =>
                    {
                        searchStarted.SetResult();
                        try
                        {
                            await Task.Delay(Timeout.Infinite, cancellation.Token);
                        }
                        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                        {
                        }
                    });
                }
                else
                {
                    handler.Handle(command);
                }
            });

            await searchStarted.Task;
            Assert.Equal("readyok" + Environment.NewLine, protocol.ToString());
            Assert.NotNull(activeSearch);
            Assert.False(activeSearch.IsCompleted);
            Assert.False(cancellation.IsCancellationRequested);
        }
        finally
        {
            cancellation.Cancel();
            if (activeSearch is not null)
            {
                await activeSearch;
            }
        }
    }
}
