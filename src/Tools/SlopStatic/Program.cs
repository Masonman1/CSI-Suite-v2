namespace SlopStatic;

internal static class Program
{
    private static int Main(string[] args)
    {
        return SlopStaticCommand.Execute(args, Console.Out);
    }
}
