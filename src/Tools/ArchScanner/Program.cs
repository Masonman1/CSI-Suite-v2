namespace ArchScanner;

internal static class Program
{
    private static int Main(string[] args)
    {
        return Command.Execute(args, Console.Out, Console.In);
    }
}
