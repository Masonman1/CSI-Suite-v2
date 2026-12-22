using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TypewriterTool : ISurfaceTool
{
    private readonly MarkupLayer _layer;
    private readonly DrawingGroup _preview;
    private readonly SurfaceToolDefaults _defaults;
    private TypewriterMarkup? _draft;

    public TypewriterTool(MarkupLayer layer, DrawingGroup preview, SurfaceToolDefaults defaults)
    {
        ArgumentNullException.ThrowIfNull(layer);
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(defaults);
        _layer = layer;
        _preview = preview;
        _defaults = defaults;
    }

    public event Action<IMarkup>? Committed;

    public Cursor Cursor => Cursors.Cross;

    public bool Pending => _draft is not null;

    internal TypewriterMarkup? Draft => _draft;

    public void PointerDown(Point point)
    {
        if (_draft is not null)
        {
            return;
        }

        _draft = new TypewriterMarkup(point, _defaults.Text);
    }

    public void PointerMove(Point point)
    {
    }

    public void PointerUp(Point point)
    {
    }

    public void Cancel()
    {
        Discard();
        SurfaceTool.ClearPreview(_preview);
    }

    internal void Complete(TypewriterMarkup markup)
    {
        ArgumentNullException.ThrowIfNull(markup);
        if (!ReferenceEquals(_draft, markup))
        {
            return;
        }

        _draft = null;
        if (string.IsNullOrWhiteSpace(markup.Text))
        {
            return;
        }

        _layer.Add(markup);
        _layer.Rebuild();
        Committed?.Invoke(markup);
    }

    internal void Discard()
    {
        _draft = null;
    }
}
