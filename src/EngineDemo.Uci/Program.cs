namespace EngineDemo.Uci;

internal static class Program
{
    private static void Main()
    {
        var output = new UciOutput(Console.Out, Console.Error);
        UciTransport.Run(Console.In, output, static _ => { });
    }
}
