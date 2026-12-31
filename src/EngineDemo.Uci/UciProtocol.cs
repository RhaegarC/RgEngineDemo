namespace EngineDemo.Uci;

public sealed class UciProtocol
{
    private readonly UciOutput _output;

    public UciProtocol(UciOutput output)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    public void Handle(UciCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        switch (command.Command)
        {
            case "uci":
                _output.WriteProtocolLine("id name RgChess");
                _output.WriteProtocolLine("id author Rhaegar Cheng");
                _output.WriteProtocolLine("uciok");
                break;
            case "isready":
                _output.WriteProtocolLine("readyok");
                break;
        }
    }
}
