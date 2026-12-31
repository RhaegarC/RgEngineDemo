using EngineDemo.Uci;

namespace EngineDemo.Uci.Tests;

/// <summary>Tests line-oriented transport and redirected stream handling.</summary>
public sealed class UciTransportTests
{
    /// <summary>Quit stops line dispatch and produces no protocol or diagnostic output.</summary>
    [Fact]
    public void Run_QuitStopsInputLoopWithoutOutput()
    {
        using var input = new StringReader("uci\nquit\nisready\n");
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);
        var received = new List<string>();

        UciTransport.Run(input, output, command => received.Add(command.Command));

        Assert.Equal(["uci", "quit"], received);
        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Equal(string.Empty, diagnostics.ToString());
    }
    /// <summary>Each input line is dispatched and failures are confined to stderr.</summary>
    [Fact]
    public void Run_DispatchesCompleteLinesAndSeparatesDiagnostics()
    {
        using var input = new StringReader("uci\r\nisready\n\nbroken\n");
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var received = new List<string>();
        var output = new UciOutput(protocol, diagnostics);

        UciTransport.Run(input, output, command =>
        {
            received.Add(command.Command);
            if (command.Command == "broken")
            {
                throw new FormatException("bad command");
            }
        });

        Assert.Equal(["uci", "isready", "broken"], received);
        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Contains("bad command", diagnostics.ToString());
    }
}
