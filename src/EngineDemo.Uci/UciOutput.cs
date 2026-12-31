namespace EngineDemo.Uci;

public sealed class UciOutput
{
    private readonly TextWriter _standardOutput;
    private readonly TextWriter _standardError;
    private readonly object _protocolLock = new();
    private readonly object _diagnosticLock = new();

    public UciOutput(TextWriter standardOutput, TextWriter standardError)
    {
        _standardOutput = standardOutput ?? throw new ArgumentNullException(nameof(standardOutput));
        _standardError = standardError ?? throw new ArgumentNullException(nameof(standardError));
    }

    public void WriteProtocolLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Contains('\r') || line.Contains('\n'))
        {
            throw new ArgumentException("A protocol write must contain exactly one line.", nameof(line));
        }

        lock (_protocolLock)
        {
            _standardOutput.WriteLine(line);
            _standardOutput.Flush();
        }
    }

    public void WriteDiagnostic(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var singleLine = message.Replace('\r', ' ').Replace('\n', ' ');
        lock (_diagnosticLock)
        {
            _standardError.WriteLine(singleLine);
            _standardError.Flush();
        }
    }
}
