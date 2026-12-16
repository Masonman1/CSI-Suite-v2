using System.Windows.Input;

namespace PdfViewer;

internal enum MarkupToolKind
{
    None,
    Line,
    Arrow,
    Rectangle,
    Typewriter,
    TextBox,
    Approved,
    Draft,
    Confidential,
    Final,
    Image,
}

internal static class MarkupTools
{
    public static string Name(MarkupToolKind kind)
    {
        return kind switch
        {
            MarkupToolKind.Line => "Line",
            MarkupToolKind.Arrow => "Arrow",
            MarkupToolKind.Rectangle => "Rectangle",
            MarkupToolKind.Typewriter => "Typewriter",
            MarkupToolKind.TextBox => "Text box",
            MarkupToolKind.Approved => "Approved",
            MarkupToolKind.Draft => "Draft",
            MarkupToolKind.Confidential => "Confidential",
            MarkupToolKind.Final => "Final",
            MarkupToolKind.Image => "Image",
            _ => string.Empty,
        };
    }

    public static Cursor? Cursor(MarkupToolKind kind)
    {
        return kind switch
        {
            MarkupToolKind.Line or MarkupToolKind.Arrow or MarkupToolKind.Rectangle => Cursors.Arrow,
            MarkupToolKind.Typewriter => Cursors.IBeam,
            _ => null,
        };
    }
}
