using EngineDemo.Uci;

namespace EngineDemo.Uci.Tests;

/// <summary>Tests UCI handshake and readiness responses.</summary>
public sealed class UciProtocolTests
{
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
            string.Join(Environment.NewLine, "id name RgChess", "id author Rhaegar Cheng", "uciok") + Environment.NewLine,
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
