using System.Windows;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal abstract class TextStyleMarkup
{
    protected TextStyleMarkup(SurfaceText style)
        : this(style, new TextContent(string.Empty, style))
    {
    }

    protected TextStyleMarkup(SurfaceText style, TextContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Style = style;
        Content = content;
    }

    public TextContent Content { get; }

    protected SurfaceText Style { get; set; }

    public string Text => Content.Text;

    public string FontFamily => Content.FontFamily;

    public double FontSize => Content.FontSize;

    public Color Color => Content.Color;

    public bool Bold => Content.Bold;

    public bool Italic => Content.Italic;

    public bool Underline => Content.Underline;

    public HorizontalAlignment HorizontalAlignment => Content.HorizontalAlignment;

    public VerticalAlignment VerticalAlignment => Content.VerticalAlignment;

    [SuppressMessage("NDepend", "ND1701:PotentiallyDeadMethods", Justification = "ITextEdit implementation.")]
    public void ApplyStyle(
        bool bold,
        bool italic,
        bool underline,
        HorizontalAlignment horizontalAlignment,
        VerticalAlignment verticalAlignment)
    {
        Content.ApplyStyle(bold, italic, underline, horizontalAlignment, verticalAlignment);
        Style = new SurfaceText
        {
            FontFamily = Style.FontFamily,
            FontSize = Content.FontSize,
            Color = Content.Color,
            Bold = bold,
            Italic = italic,
            Underline = underline,
            HorizontalAlignment = horizontalAlignment,
            VerticalAlignment = verticalAlignment,
            Fill = Style.Fill,
            FillOpacity = Style.FillOpacity,
            Thickness = Style.Thickness,
            Border = Style.Border
        };
    }

    public virtual void BeginEdit()
    {
        Content.BeginEdit();
    }

    public virtual void Commit(string text)
    {
        Content.Commit(text);
    }

    public virtual void Cancel()
    {
        Content.Cancel();
    }
}
