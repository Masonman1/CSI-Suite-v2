namespace PdfViewer;

public enum ArrowEnds
{
    Start,
    End,
    Both
}

public enum ArrowHead
{
    Open,
    Filled
}

internal static class ArrowEnd
{
    internal const double DefaultSize = 12;

    internal static bool IsSize(double size)
    {
        return !double.IsNaN(size) && !double.IsInfinity(size) && size > 0;
    }
}
