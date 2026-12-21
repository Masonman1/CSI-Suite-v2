using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class TextEditAdorner : System.Windows.Documents.Adorner
{
    private readonly PassCanvas _canvas = new();
    private readonly SurfaceTextEditor _editor;

    internal TextEditAdorner(
        UIElement adorned,
        TextPlacement placement,
        Action<string> commit,
        Action cancel,
        bool typewriter = false,
        Action? escape = null,
        bool textBox = false)
        : base(adorned)
    {
        ArgumentNullException.ThrowIfNull(commit);
        ArgumentNullException.ThrowIfNull(cancel);
        _editor = new SurfaceTextEditor(_canvas, placement, commit, cancel, typewriter, escape, textBox);
        AddVisualChild(_canvas);
        AddLogicalChild(_canvas);
        Focusable = false;
    }

    protected override int VisualChildrenCount => 1;

    protected override IEnumerator LogicalChildren
    {
        get
        {
            yield return _canvas;
        }
    }

    internal void FocusEditor()
    {
        _editor.Focus();
    }

    internal void Apply(TextPlacement placement)
    {
        _editor.Apply(placement);
    }

    internal void Move(Rect viewBounds, double zoom)
    {
        _editor.Move(viewBounds, zoom);
    }

    internal void Commit()
    {
        _editor.Commit();
    }

    internal void Close()
    {
        _editor.Close();
    }

    protected override Visual GetVisualChild(int index)
    {
        if (index != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _canvas;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        var width = double.IsInfinity(constraint.Width) ? AdornedElement.RenderSize.Width : constraint.Width;
        var height = double.IsInfinity(constraint.Height) ? AdornedElement.RenderSize.Height : constraint.Height;
        var size = new Size(width, height);
        _canvas.Measure(size);
        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _canvas.Arrange(new Rect(finalSize));
        return finalSize;
    }

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
    {
        return null;
    }

    private sealed class PassCanvas : Canvas
    {
        protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
        {
            return null;
        }
    }
}
