namespace EngineDemo.Uci;

public static class UciTransport
{
    public static void Run(TextReader input, UciOutput output, Action<UciCommand> dispatch)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(dispatch);

        string? line;
        while ((line = input.ReadLine()) is not null)
        {
            var command = UciCommandTokenizer.Parse(line);
            if (command is null)
            {
                continue;
            }

            try
            {
                dispatch(command);
                if (command.Command == "quit")
                {
                    break;
                }
            }
            catch (Exception exception)
            {
                output.WriteDiagnostic(exception.Message);
            }
        }
    }
}
