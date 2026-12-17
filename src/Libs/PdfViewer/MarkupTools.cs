using System.Windows.Input;

namespace PdfViewer;

internal enum MarkupToolKind
{
    None,
    Line,
    Arrow,
    Rectangle,
    Highlight,
    Typewriter,
    TextBox,
    Callout,
    Cloud,
    Approved,
    Draft,
    Confidential,
    Final,
    Image,
    Pdf,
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
            MarkupToolKind.Highlight => "Highlight",
            MarkupToolKind.Typewriter => "Typewriter",
            MarkupToolKind.TextBox => "Text box",
            MarkupToolKind.Callout => "Callout",
            MarkupToolKind.Cloud => "Cloud",
            MarkupToolKind.Approved => "Approved",
            MarkupToolKind.Draft => "Draft",
            MarkupToolKind.Confidential => "Confidential",
            MarkupToolKind.Final => "Final",
            MarkupToolKind.Image => "Image",
            MarkupToolKind.Pdf => "Stamp",
            _ => string.Empty,
        };
    }

    public static Cursor? Cursor(MarkupToolKind kind)
    {
        return kind switch
        {
            MarkupToolKind.Line or MarkupToolKind.Arrow or MarkupToolKind.Rectangle or MarkupToolKind.Highlight or MarkupToolKind.Callout or MarkupToolKind.Cloud => Cursors.Arrow,
            MarkupToolKind.Typewriter => TypewriterCursor.Beam,
            _ => null,
        };
    }
}
