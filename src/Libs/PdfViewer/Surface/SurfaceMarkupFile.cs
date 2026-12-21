using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;

namespace PdfViewer;

internal readonly record struct PlacedSurfaceMarkup(int Page, IMarkup Markup);

internal static class SurfaceMarkupFile
{
    private const string EntryName = "CSISurface";
    private const string PayloadName = "Payload";
    private const string RectangleKind = "Rectangle";
    private const string LineKind = "Line";
    private const string ArrowKind = "Arrow";
    private const string CloudKind = "Cloud";
    private const string TextBoxKind = "TextBox";
    private const string TypewriterKind = "Typewriter";
    private const string CalloutKind = "Callout";
    private const string StampKind = "Stamp";
    private const string HighlightKind = "Highlight";
    private const string StrikeThroughKind = "StrikeThrough";

    public static byte[] Write(byte[] pdf, IReadOnlyList<PlacedSurfaceMarkup> markups)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(markups);
        return PdfPayload.Write(pdf, EntryName, PayloadName, Payload(markups));
    }

    public static IReadOnlyList<PlacedSurfaceMarkup> Read(byte[] pdf, BandOffset offset)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(offset);
        var payload = PdfPayload.Read(pdf, EntryName, PayloadName);
        if (payload is null)
        {
            return [];
        }

        FileDocument? file;
        try
        {
            file = JsonSerializer.Deserialize<FileDocument>(payload);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The saved markup is invalid.", ex);
        }

        if (file is null || file.Items is null)
        {
            throw new InvalidDataException("The saved markup is missing.");
        }

        var markups = new List<PlacedSurfaceMarkup>(file.Items.Count);
        foreach (var item in file.Items)
        {
            markups.Add(Placed(item, offset));
        }

        return markups;
    }

    private static byte[]? Payload(IReadOnlyList<PlacedSurfaceMarkup> markups)
    {
        if (markups.Count == 0)
        {
            return null;
        }

        var items = new List<ItemRecord>(markups.Count);
        foreach (var placed in markups)
        {
            ArgumentNullException.ThrowIfNull(placed.Markup);
            items.Add(Record(placed));
        }

        return JsonSerializer.SerializeToUtf8Bytes(new FileDocument { Items = items });
    }

    private static ItemRecord Record(PlacedSurfaceMarkup placed)
    {
        var page = placed.Page;
        switch (placed.Markup)
        {
            case RectangleMarkup rectangle:
                return StrokeRecord(RectangleKind, page, rectangle.Bounds, rectangle.Color, rectangle.Thickness);
            case LineMarkup line:
                return SegmentRecord(LineKind, page, line.Start, line.End, line.Color, line.Thickness);
            case ArrowMarkup arrow:
                return SegmentRecord(ArrowKind, page, arrow.Start, arrow.End, arrow.Color, arrow.Thickness);
            case CloudMarkup cloud:
                return CloudRecord(page, cloud);
            case TextBoxMarkup box:
                return TextRecord(TextBoxKind, page, box.Bounds, box.Text, box.FontFamily, box.FontSize, box.Color);
            case TypewriterMarkup typewriter:
                var typewriterRecord = new ItemRecord
                {
                    Kind = TypewriterKind,
                    Page = page,
                    X = typewriter.Insertion.X,
                    Y = typewriter.Insertion.Y,
                    Text = typewriter.Text,
                    FontFamily = typewriter.FontFamily,
                    FontSize = typewriter.FontSize
                };
                Paint(typewriterRecord, typewriter.Color);
                return typewriterRecord;
            case Surface.CalloutMarkup callout:
                var calloutRecord = TextRecord(CalloutKind, page, callout.Box, callout.Text, callout.FontFamily, callout.FontSize, callout.Color);
                calloutRecord.Tips = Tips(callout);
                PaintBorder(calloutRecord, callout.BorderColor);
                PaintFill(calloutRecord, callout.FillColor);
                calloutRecord.FillOpacity = callout.FillOpacity;
                return calloutRecord;
            case Surface.StampMarkup stamp:
                return new ItemRecord
                {
                    Kind = StampKind,
                    Page = page,
                    X = stamp.Bounds.X,
                    Y = stamp.Bounds.Y,
                    Width = stamp.Bounds.Width,
                    Height = stamp.Bounds.Height,
                    Rotation = stamp.Angle,
                    Pdf = stamp.Pdf
                };
            case HighlightMarkup highlight:
                var highlightRecord = new ItemRecord
                {
                    Kind = HighlightKind,
                    Page = page,
                    Bands = WrittenBands(highlight.Bands)
                };
                Paint(highlightRecord, highlight.Color);
                return highlightRecord;
            case StrikeThroughMarkup strike:
                var strikeRecord = new ItemRecord
                {
                    Kind = StrikeThroughKind,
                    Page = page,
                    Bands = WrittenBands(strike.Bands),
                    Thickness = strike.Thickness
                };
                Paint(strikeRecord, strike.Color);
                return strikeRecord;
            default:
                throw new InvalidOperationException("The markup cannot be saved.");
        }
    }

    private static PlacedSurfaceMarkup Placed(ItemRecord record, BandOffset offset)
    {
        if (record.Page < 1)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        IMarkup markup = record.Kind switch
        {
            RectangleKind => new RectangleMarkup(Corner(Bounds(record), end: false), Corner(Bounds(record), end: true), Stroke(record)),
            LineKind => new LineMarkup(Point(record.X, record.Y), Point(record.X2, record.Y2), Stroke(record)),
            ArrowKind => new ArrowMarkup(Point(record.X, record.Y), Point(record.X2, record.Y2), Stroke(record)),
            CloudKind => CloudMarkup.Restore(Vertices(record), Stroke(record)),
            TextBoxKind => TextBoxMarkup.Restore(Bounds(record), Text(record), record.Text ?? string.Empty),
            TypewriterKind => TypewriterMarkup.Restore(Point(record.X, record.Y), Text(record), record.Text ?? string.Empty),
            CalloutKind => Surface.CalloutMarkup.Restore(
                Bounds(record),
                Tips(record),
                Text(record),
                new SurfaceCallout(Border(record), Text(record).Color, Fill(record), FillOpacity(record)),
                record.Text ?? string.Empty),
            StampKind => Surface.StampMarkup.Restore(Bounds(record), RequiredPdf(record), Rotation(record)),
            HighlightKind => HighlightMarkup.Restore(ReadBands(record), Ink(record), offset),
            StrikeThroughKind => StrikeThroughMarkup.Restore(ReadBands(record), Stroke(record), offset),
            _ => throw new InvalidDataException("The saved markup is invalid.")
        };
        return new PlacedSurfaceMarkup(record.Page, markup);
    }

    private static ItemRecord CloudRecord(int page, CloudMarkup cloud)
    {
        var record = new ItemRecord
        {
            Kind = CloudKind,
            Page = page,
            Vertices = WrittenVertices(cloud),
            Thickness = cloud.Thickness
        };
        Paint(record, cloud.Color);
        return record;
    }

    private static ItemRecord SegmentRecord(string kind, int page, Point start, Point end, Color color, double thickness)
    {
        var record = new ItemRecord
        {
            Kind = kind,
            Page = page,
            X = start.X,
            Y = start.Y,
            X2 = end.X,
            Y2 = end.Y,
            Thickness = thickness
        };
        Paint(record, color);
        return record;
    }

    private static ItemRecord StrokeRecord(string kind, int page, Rect bounds, Color color, double thickness)
    {
        var record = new ItemRecord
        {
            Kind = kind,
            Page = page,
            X = bounds.X,
            Y = bounds.Y,
            Width = bounds.Width,
            Height = bounds.Height,
            Thickness = thickness
        };
        Paint(record, color);
        return record;
    }

    private static ItemRecord TextRecord(string kind, int page, Rect bounds, string text, string fontFamily, double fontSize, Color color)
    {
        var record = new ItemRecord
        {
            Kind = kind,
            Page = page,
            X = bounds.X,
            Y = bounds.Y,
            Width = bounds.Width,
            Height = bounds.Height,
            Text = text,
            FontFamily = fontFamily,
            FontSize = fontSize
        };
        Paint(record, color);
        return record;
    }

    private static List<PointRecord> Tips(Surface.CalloutMarkup callout)
    {
        var tips = new List<PointRecord>(callout.LeaderCount);
        for (var index = 0; index < callout.LeaderCount; index++)
        {
            var tip = callout.LeaderTip(index);
            tips.Add(new PointRecord { X = tip.X, Y = tip.Y });
        }

        return tips;
    }

    private static List<PointRecord> WrittenVertices(CloudMarkup cloud)
    {
        var vertices = new List<PointRecord>(cloud.Vertices.Count);
        foreach (var vertex in cloud.Vertices)
        {
            vertices.Add(new PointRecord { X = vertex.X, Y = vertex.Y });
        }

        return vertices;
    }

    private static Point[] Vertices(ItemRecord record)
    {
        if (record.Vertices is null || record.Vertices.Count < CloudMarkup.MinimumVertices)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        var vertices = new Point[record.Vertices.Count];
        for (var index = 0; index < record.Vertices.Count; index++)
        {
            var vertex = record.Vertices[index];
            vertices[index] = Point(vertex.X, vertex.Y);
        }

        if (!CloudMarkup.IsValid(vertices))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return vertices;
    }

    private static Point[] Tips(ItemRecord record)
    {
        if (record.Tips is null || record.Tips.Count == 0)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        var tips = new Point[record.Tips.Count];
        for (var index = 0; index < record.Tips.Count; index++)
        {
            var tip = record.Tips[index];
            tips[index] = Point(tip.X, tip.Y);
        }

        return tips;
    }

    private static List<BandRecord> WrittenBands(IReadOnlyList<Rect> source)
    {
        var bands = new List<BandRecord>(source.Count);
        foreach (var band in source)
        {
            bands.Add(new BandRecord
            {
                X = band.X,
                Y = band.Y,
                Width = band.Width,
                Height = band.Height
            });
        }

        return bands;
    }

    private static Rect[] ReadBands(ItemRecord record)
    {
        if (record.Bands is not { Count: > 0 } bands)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        var result = new Rect[bands.Count];
        for (var index = 0; index < bands.Count; index++)
        {
            result[index] = BandRect(bands[index]);
        }

        return result;
    }

    private static Rect BandRect(BandRecord band)
    {
        var rect = Bounds(new ItemRecord
        {
            X = band.X,
            Y = band.Y,
            Width = band.Width,
            Height = band.Height
        });
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return rect;
    }

    private static byte[] RequiredPdf(ItemRecord record)
    {
        if (record.Pdf is not { Length: > 0 } pdf)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return pdf;
    }

    private static SurfaceStroke Stroke(ItemRecord record)
    {
        if (!SurfaceStroke.IsThickness(record.Thickness))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new SurfaceStroke(Ink(record), record.Thickness);
    }

    private static SurfaceText Text(ItemRecord record)
    {
        if (string.IsNullOrWhiteSpace(record.FontFamily) || !SurfaceText.IsFontSize(record.FontSize))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new SurfaceText(record.FontFamily, record.FontSize, Ink(record));
    }

    private static Rect Bounds(ItemRecord record)
    {
        if (!double.IsFinite(record.X) || !double.IsFinite(record.Y) || !double.IsFinite(record.Width) || !double.IsFinite(record.Height)
            || record.Width < 0 || record.Height < 0)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new Rect(record.X, record.Y, record.Width, record.Height);
    }

    private static double Rotation(ItemRecord record)
    {
        if (!double.IsFinite(record.Rotation))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return record.Rotation;
    }

    private static Point Corner(Rect bounds, bool end)
    {
        return end ? bounds.BottomRight : bounds.TopLeft;
    }

    private static Point Point(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new Point(x, y);
    }

    private static Color Ink(ItemRecord record)
    {
        return Color.FromArgb(record.A, record.R, record.G, record.B);
    }

    private static Color Border(ItemRecord record)
    {
        return Color.FromArgb(record.BorderA, record.BorderR, record.BorderG, record.BorderB);
    }

    private static Color Fill(ItemRecord record)
    {
        return Color.FromArgb(record.FillA, record.FillR, record.FillG, record.FillB);
    }

    private static double FillOpacity(ItemRecord record)
    {
        if (!SurfaceCallout.IsOpacity(record.FillOpacity))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return record.FillOpacity;
    }

    private static void Paint(ItemRecord record, Color color)
    {
        record.A = color.A;
        record.R = color.R;
        record.G = color.G;
        record.B = color.B;
    }

    private static void PaintBorder(ItemRecord record, Color color)
    {
        record.BorderA = color.A;
        record.BorderR = color.R;
        record.BorderG = color.G;
        record.BorderB = color.B;
    }

    private static void PaintFill(ItemRecord record, Color color)
    {
        record.FillA = color.A;
        record.FillR = color.R;
        record.FillG = color.G;
        record.FillB = color.B;
    }

    private sealed class FileDocument
    {
        public List<ItemRecord>? Items { get; set; }
    }

    private sealed class ItemRecord
    {
        public string? Kind { get; set; }

        public int Page { get; set; }

        public double X { get; set; }

        public double Y { get; set; }

        public double Width { get; set; }

        public double Height { get; set; }

        public double X2 { get; set; }

        public double Y2 { get; set; }

        public string? Text { get; set; }

        public string? FontFamily { get; set; }

        public double FontSize { get; set; }

        public byte A { get; set; }

        public byte R { get; set; }

        public byte G { get; set; }

        public byte B { get; set; }

        public double Thickness { get; set; }

        public double FillOpacity { get; set; }

        public double Rotation { get; set; }

        public byte BorderA { get; set; }

        public byte BorderR { get; set; }

        public byte BorderG { get; set; }

        public byte BorderB { get; set; }

        public byte FillA { get; set; }

        public byte FillR { get; set; }

        public byte FillG { get; set; }

        public byte FillB { get; set; }

        public List<PointRecord>? Tips { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<PointRecord>? Vertices { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public byte[]? Pdf { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<BandRecord>? Bands { get; set; }
    }

    private sealed class BandRecord
    {
        public double X { get; set; }

        public double Y { get; set; }

        public double Width { get; set; }

        public double Height { get; set; }
    }

    private sealed class PointRecord
    {
        public double X { get; set; }

        public double Y { get; set; }
    }
}
