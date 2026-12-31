using EngineDemo.Uci;

namespace EngineDemo.Uci.Tests;

/// <summary>Tests protocol output serialization and stream separation.</summary>
public sealed class UciOutputTests
{
    /// <summary>Concurrent writers emit complete individual protocol lines.</summary>
    [Fact]
    public async Task WriteProtocolLine_SerializesConcurrentWriters()
    {
        var writer = new OverlapDetectingTextWriter();
        var output = new UciOutput(writer, TextWriter.Null);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(worker => Task.Run(() =>
        {
            for (var line = 0; line < 40; line++)
            {
                output.WriteProtocolLine($"worker-{worker}-line-{line}");
            }
        })));

        Assert.False(writer.ObservedOverlap);
        Assert.Equal(320, writer.Lines.Count);
        Assert.Equal(320, writer.Lines.Distinct().Count());
        Assert.All(writer.Lines, line => Assert.Matches("^worker-[0-7]-line-(?:[0-9]|[1-3][0-9])$", line));
    }

    /// <summary>Protocol lines reject embedded line breaks.</summary>
    [Theory]
    [InlineData("uci\nuciok")]
    [InlineData("uci\ruciok")]
    public void WriteProtocolLine_RejectsEmbeddedLineBreaks(string line)
    {
        var output = new UciOutput(TextWriter.Null, TextWriter.Null);

        Assert.Throws<ArgumentException>(() => output.WriteProtocolLine(line));
    }

    /// <summary>Protocol writes flush immediately after a complete line.</summary>
    [Fact]
    public void WriteProtocolLine_FlushesOutput()
    {
        using var protocol = new FlushTrackingTextWriter();
        var output = new UciOutput(protocol, TextWriter.Null);

        output.WriteProtocolLine("uciok");

        Assert.Equal("uciok" + Environment.NewLine, protocol.ToString());
        Assert.Equal(1, protocol.FlushCount);
    }

    /// <summary>Diagnostics are written only to the diagnostic stream.</summary>
    [Fact]
    public void WriteDiagnostic_DoesNotWriteToProtocolStream()
    {
        using var protocol = new StringWriter();
        using var diagnostics = new StringWriter();
        var output = new UciOutput(protocol, diagnostics);

        output.WriteDiagnostic("invalid command");

        Assert.Equal(string.Empty, protocol.ToString());
        Assert.Contains("invalid command", diagnostics.ToString());
    }

    private sealed class OverlapDetectingTextWriter : TextWriter
    {
        private readonly object _linesLock = new();
        private int _activeWrites;

        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
        public List<string> Lines { get; } = [];
        public bool ObservedOverlap { get; private set; }

        public override void WriteLine(string? value)
        {
            if (Interlocked.Increment(ref _activeWrites) != 1)
            {
                ObservedOverlap = true;
            }

            Thread.Sleep(1);
            lock (_linesLock)
            {
                Lines.Add(value ?? string.Empty);
            }

            Interlocked.Decrement(ref _activeWrites);
        }
    }

    private sealed class FlushTrackingTextWriter : StringWriter
    {
        public int FlushCount { get; private set; }

        public override void Flush()
        {
            FlushCount++;
            base.Flush();
        }
    }
}
