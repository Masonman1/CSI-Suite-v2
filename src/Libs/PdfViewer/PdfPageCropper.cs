using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfLibrary.Content;
using PdfLibrary.Document;
using PdfLibrary.Rendering;
using PdfLibrary.Structure;
using PathSegment = PdfLibrary.Rendering.PathSegment;

namespace PdfViewer;

internal static class PdfPageCropper
{
    private const double AxisTolerance = 0.001;

    // pageRectangle is page space: top-left, Y down, DIPs at zoom 1.
    public static byte[] Crop(PdfDocument document, int pageNumber, Rect pageRectangle)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!(pageRectangle.Width > 0) || !(pageRectangle.Height > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(pageRectangle));
        }

        if (pageNumber < 1 || pageNumber > document.PageCount)
        {
            throw new ArgumentOutOfRangeException(nameof(pageNumber));
        }

        var page = document.GetPage(pageNumber - 1)
            ?? throw new ArgumentOutOfRangeException(nameof(pageNumber));
        if (page.Rotate != 0)
        {
            throw new InvalidOperationException("Only unrotated pages can be cropped.");
        }

        var view = Box(page.GetCropBox());
        var selection = ToPdf(view, pageRectangle);
        if (Misses(selection, view))
        {
            throw new ArgumentOutOfRangeException(nameof(pageRectangle));
        }

        var recorded = RecordingRenderTarget.Record(page, 1);
        return PdfDocumentBuilder.Create()
            .AddPage(new PdfSize(selection.Width, selection.Height), target => Write(target, recorded.Commands, selection))
            .ToByteArray();
    }

    private static void Write(PdfPageBuilder target, IReadOnlyList<DrawCommand> commands, PdfBox selection)
    {
        foreach (var command in commands)
        {
            switch (command)
            {
                case FillCommand fill:
                    Paint(target, fill.Segments, fill.State, fill: true, stroke: false, fill.EvenOdd, selection);
                    break;
                case StrokeCommand stroke:
                    Paint(target, stroke.Segments, stroke.State, fill: false, stroke: true, evenOdd: false, selection);
                    break;
                case FillStrokeCommand both:
                    Paint(target, both.Segments, both.State, fill: true, stroke: true, both.EvenOdd, selection);
                    break;
                case ImageCommand image:
                    PaintImage(target, image, selection);
                    break;
                case GroupCommand group:
                    Write(target, group.Content.Commands, selection);
                    break;
            }
        }
    }

    private static void PaintImage(PdfPageBuilder target, ImageCommand image, PdfBox selection)
    {
        var ctm = image.Ctm;
        if (Math.Abs(ctm.M12) > AxisTolerance || Math.Abs(ctm.M21) > AxisTolerance)
        {
            return;
        }

        var x = (double)ctm.M31;
        var y = (double)ctm.M32;
        var width = (double)ctm.M11;
        var height = (double)ctm.M22;
        if (width < 0)
        {
            x += width;
            width = -width;
        }

        if (height < 0)
        {
            y += height;
            height = -height;
        }

        if (width <= 0 || height <= 0 || image.Width <= 0 || image.Height <= 0)
        {
            return;
        }

        var stride = image.Width * 4;
        if (image.Rgba.Length < stride * image.Height)
        {
            return;
        }

        var bounds = new PdfBox(x, y, x + width, y + height);
        if (Misses(bounds, selection))
        {
            return;
        }

        target.AddImage(
            Jpeg(image.Rgba, image.Width, image.Height, image.Alpha),
            x - selection.Left,
            y - selection.Bottom,
            width,
            height);
    }

    private static byte[] Jpeg(byte[] rgba, int width, int height, AlphaMode alpha)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var red = rgba[i];
            var green = rgba[i + 1];
            var blue = rgba[i + 2];
            var opacity = rgba[i + 3];
            if (alpha == AlphaMode.Premultiplied && opacity > 0 && opacity < 255)
            {
                red = (byte)(red * 255 / opacity);
                green = (byte)(green * 255 / opacity);
                blue = (byte)(blue * 255 / opacity);
            }

            pixels[i] = blue;
            pixels[i + 1] = green;
            pixels[i + 2] = red;
            pixels[i + 3] = 255;
        }

        var source = BitmapSource.Create(
            width,
            height,
            PdfUnits.DipPerInch,
            PdfUnits.DipPerInch,
            PixelFormats.Bgra32,
            null,
            pixels,
            width * 4);
        source.Freeze();
        var encoder = new JpegBitmapEncoder { QualityLevel = 100 };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static void Paint(
        PdfPageBuilder target,
        IReadOnlyList<PathSegment> segments,
        PdfGraphicsState state,
        bool fill,
        bool stroke,
        bool evenOdd,
        PdfBox selection)
    {
        if (!TryBounds(segments, out var bounds) || Misses(bounds, selection))
        {
            return;
        }

        var fillColor = fill && !state.FillPaintsNothing
            ? ColorOf(state.ResolvedFillColor, state.ResolvedFillColorSpace)
            : null;
        var strokeColor = stroke && !state.StrokePaintsNothing
            ? ColorOf(state.ResolvedStrokeColor, state.ResolvedStrokeColorSpace)
            : null;
        if (fillColor is null && strokeColor is null)
        {
            return;
        }

        var path = target.AddPath();
        foreach (var segment in segments)
        {
            switch (segment)
            {
                case MoveToSegment move:
                    path.MoveTo(move.X - selection.Left, move.Y - selection.Bottom);
                    break;
                case LineToSegment line:
                    path.LineTo(line.X - selection.Left, line.Y - selection.Bottom);
                    break;
                case CurveToSegment curve:
                    path.CurveTo(
                        curve.X1 - selection.Left,
                        curve.Y1 - selection.Bottom,
                        curve.X2 - selection.Left,
                        curve.Y2 - selection.Bottom,
                        curve.X3 - selection.Left,
                        curve.Y3 - selection.Bottom);
                    break;
                case ClosePathSegment:
                    path.ClosePath();
                    break;
            }
        }

        if (fillColor is PdfColor painted)
        {
            path.Fill(painted);
            if (evenOdd)
            {
                path.FillRule(PdfFillRule.EvenOdd);
            }

            if (state.FillAlpha < 1)
            {
                path.FillOpacity(state.FillAlpha);
            }
        }

        if (strokeColor is PdfColor stroked)
        {
            path.Stroke(stroked, StrokeWidth(state));
            if (state.StrokeAlpha < 1)
            {
                path.StrokeOpacity(state.StrokeAlpha);
            }
        }

        path.Done();
    }

    private static double StrokeWidth(PdfGraphicsState state)
    {
        var area = Math.Abs((state.Ctm.M11 * state.Ctm.M22) - (state.Ctm.M12 * state.Ctm.M21));
        var scale = area > 0 ? Math.Sqrt(area) : 1;
        return state.LineWidth * scale;
    }

    private static PdfColor? ColorOf(IReadOnlyList<double> components, string space)
    {
        if (components.Count == 0)
        {
            return null;
        }

        if (space == "DeviceGray" || components.Count == 1)
        {
            return PdfColor.FromGray(components[0]);
        }

        if (space == "DeviceCMYK" && components.Count >= 4)
        {
            return PdfColor.FromCmyk(components[0], components[1], components[2], components[3]);
        }

        if (components.Count >= 3)
        {
            return PdfColor.FromRgb(components[0], components[1], components[2]);
        }

        return null;
    }

    private static bool TryBounds(IReadOnlyList<PathSegment> segments, out PdfBox bounds)
    {
        var any = false;
        double left = 0;
        double bottom = 0;
        double right = 0;
        double top = 0;
        foreach (var segment in segments)
        {
            Visit(segment, (x, y) =>
            {
                if (!any)
                {
                    left = right = x;
                    bottom = top = y;
                    any = true;
                    return;
                }

                left = Math.Min(left, x);
                right = Math.Max(right, x);
                bottom = Math.Min(bottom, y);
                top = Math.Max(top, y);
            });
        }

        bounds = any ? new PdfBox(left, bottom, right, top) : default;
        return any;
    }

    private static void Visit(PathSegment segment, Action<double, double> point)
    {
        switch (segment)
        {
            case MoveToSegment move:
                point(move.X, move.Y);
                break;
            case LineToSegment line:
                point(line.X, line.Y);
                break;
            case CurveToSegment curve:
                point(curve.X1, curve.Y1);
                point(curve.X2, curve.Y2);
                point(curve.X3, curve.Y3);
                break;
        }
    }

    private static PdfBox ToPdf(PdfBox view, Rect pageRectangle)
    {
        var left = view.Left + PdfUnits.ToPoints(pageRectangle.X);
        var top = view.Top - PdfUnits.ToPoints(pageRectangle.Y);
        var width = PdfUnits.ToPoints(pageRectangle.Width);
        var height = PdfUnits.ToPoints(pageRectangle.Height);
        return new PdfBox(left, top - height, left + width, top);
    }

    private static PdfBox Box(PdfRectangle rect)
    {
        return new PdfBox(
            Math.Min(rect.X1, rect.X2),
            Math.Min(rect.Y1, rect.Y2),
            Math.Max(rect.X1, rect.X2),
            Math.Max(rect.Y1, rect.Y2));
    }

    private static bool Misses(PdfBox rect, PdfBox other)
    {
        return rect.Right <= other.Left
            || rect.Left >= other.Right
            || rect.Top <= other.Bottom
            || rect.Bottom >= other.Top;
    }

    private readonly record struct PdfBox(double Left, double Bottom, double Right, double Top)
    {
        public double Width => Right - Left;

        public double Height => Top - Bottom;
    }
}
