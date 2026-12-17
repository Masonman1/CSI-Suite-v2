using System.Windows;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal readonly record struct PageRaster(BitmapSource? Bitmap, Rect Clip, double Zoom);

internal sealed class PageRasterCache
{
    private const double ZoomStepsPerUnit = 1000d;

    private readonly Dictionary<(int Page, int Zoom), PageRaster> _entries = new();

    internal static int Quantize(double zoom)
    {
        return (int)Math.Round(zoom * ZoomStepsPerUnit, MidpointRounding.AwayFromZero);
    }

    internal bool TryGet(int page, double zoom, out PageRaster raster)
    {
        return _entries.TryGetValue((page, Quantize(zoom)), out raster);
    }

    internal void Store(int page, double zoom, PageRaster raster)
    {
        _entries[(page, Quantize(zoom))] = raster;
    }

    internal void Clear()
    {
        _entries.Clear();
    }
}
