using EngineDemo.Core.Board;
using EngineDemo.Core.Notation;

namespace EngineDemo.Uci;

public sealed class UciProtocol
{
    private readonly UciOutput _output;
    private Position _position = PositionFactory.CreateStandardInitialPosition();

    public UciProtocol(UciOutput output)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    public Position CurrentPosition => _position;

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
            case "ucinewgame":
                _position = PositionFactory.CreateStandardInitialPosition();
                break;
            case "position":
                HandlePosition(command.Arguments);
                break;
            case "setoption":
                HandleSetOption(command.Arguments);
                break;
            case "go":
                HandleGo(command.Arguments);
                break;
            case "quit":
                break;
        }
    }

    private void HandleGo(IReadOnlyList<string> arguments)
    {
        try
        {
            UciGoArguments.Parse(arguments).ParseSearchLimits();
        }
        catch (Exception exception) when (
            exception is FormatException
            || exception is ArgumentException)
        {
            _output.WriteDiagnostic(exception.Message);
        }
    }

    private void HandleSetOption(IReadOnlyList<string> arguments)
    {
        try
        {
            var setOption = UciSetOptionArguments.Parse(arguments);
            _output.WriteDiagnostic($"Unknown option: {setOption.Name}");
        }
        catch (Exception exception) when (
            exception is FormatException
            || exception is ArgumentException)
        {
            _output.WriteDiagnostic(exception.Message);
        }
    }

    private void HandlePosition(IReadOnlyList<string> arguments)
    {
        try
        {
            var positionArguments = UciPositionArguments.Parse(arguments);
            var candidate = positionArguments.IsFen
                ? FenParser.Parse(string.Join(' ', positionArguments.FenFields))
                : PositionFactory.CreateStandardInitialPosition();

            foreach (var moveText in positionArguments.Moves)
            {
                var move = UciMove.Parse(candidate, moveText);
                candidate.MakeMove(move);
            }

            _position = candidate;
        }
        catch (Exception exception) when (
            exception is FormatException
            || exception is ArgumentException
            || exception is InvalidOperationException)
        {
            _output.WriteDiagnostic(exception.Message);
        }
    }
}
