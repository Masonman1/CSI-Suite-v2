using System.Text;
using System.Windows;

namespace PdfViewer;

internal readonly record struct TextHit(string Text, IReadOnlyList<Rect> Bands);

internal static class TextSelection
{
    public static TextHit Hit(IReadOnlyList<PageFragment> fragments, Rect drag)
    {
        ArgumentNullException.ThrowIfNull(fragments);
        var text = new StringBuilder();
        var bands = new List<Rect>();
        Rect? line = null;
        foreach (var fragment in fragments)
        {
            var bounds = fragment.Bounds;
            if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0 || !bounds.IntersectsWith(drag))
            {
                continue;
            }

            if (text.Length > 0)
            {
                var same = line is Rect previous && previous == fragment.LineBox;
                text.Append(same ? ' ' : '\n');
            }

            text.Append(fragment.Text);
            line = fragment.LineBox;
            bands.Add(bounds);
        }

        return new TextHit(text.ToString(), bands);
    }
}
