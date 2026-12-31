namespace EngineDemo.Uci;

internal static class Program
{
    private static void Main()
    {
        var output = new UciOutput(Console.Out, Console.Error);
        var protocol = new UciProtocol(output);
        UciTransport.Run(Console.In, output, protocol.Handle);
    }
}
