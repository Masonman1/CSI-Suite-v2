using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal static class PageDrawing
{
    internal static void Visit(Drawing drawing, Action<Drawing, Transform> leaf)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(leaf);
        Visit(drawing, Transform.Identity, leaf);
    }

    internal static Rect Map(Rect bounds, Transform transform)
    {
        ArgumentNullException.ThrowIfNull(transform);
        if (bounds.IsEmpty)
        {
            return Rect.Empty;
        }

        return transform.TransformBounds(bounds);
    }

    private static void Visit(Drawing drawing, Transform transform, Action<Drawing, Transform> leaf)
    {
        if (drawing is DrawingGroup group)
        {
            var next = Combine(transform, group.Transform);
            foreach (var child in group.Children)
            {
                Visit(child, next, leaf);
            }

            return;
        }

        leaf(drawing, transform);
    }

    private static Transform Combine(Transform parent, Transform? local)
    {
        if (local is null || local.Value.IsIdentity)
        {
            return parent;
        }

        if (parent.Value.IsIdentity)
        {
            return local;
        }

        var group = new TransformGroup();
        group.Children.Add(local);
        group.Children.Add(parent);
        return group;
    }
}
