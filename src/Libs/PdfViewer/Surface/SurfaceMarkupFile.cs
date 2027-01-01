using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal readonly record struct PlacedSurfaceMarkup(int Page, IMarkup Markup);

[SuppressMessage("NDepend", "ND1000:AvoidTypesTooBig", Justification = "single-concern markup file owner.")]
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

    public static IReadOnlyList<PlacedSurfaceMarkup> Read(byte[] pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);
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
            markups.Add(Placed(item));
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
                return FilledStrokeRecord(RectangleKind, page, rectangle.Bounds, rectangle.Stroke);
            case LineMarkup line:
                return SegmentRecord(LineKind, page, line.Start, line.End, line.Color, line.Thickness);
            case ArrowMarkup arrow:
                return ArrowRecord(page, arrow);
            case CloudMarkup cloud:
                return CloudRecord(page, cloud);
            case TextBoxMarkup box:
                var textBoxRecord = TextRecord(TextBoxKind, page, box.Bounds, box.Text, Style(box.Content, box.Fill, box.FillOpacity, box.Thickness));
                textBoxRecord.Thickness = box.Thickness;
                PaintFill(textBoxRecord, box.Fill);
                textBoxRecord.FillOpacity = box.FillOpacity;
                PaintBorder(textBoxRecord, box.Border);
                textBoxRecord.BorderSet = true;
                return textBoxRecord;
            case TypewriterMarkup typewriter:
                var typewriterRecord = TextRecord(
                    TypewriterKind,
                    page,
                    new Rect(typewriter.Insertion, typewriter.Insertion),
                    typewriter.Text,
                    Style(typewriter.Content));
                typewriterRecord.X = typewriter.Insertion.X;
                typewriterRecord.Y = typewriter.Insertion.Y;
                typewriterRecord.Width = 0;
                typewriterRecord.Height = 0;
                return typewriterRecord;
            case CalloutMarkup callout:
                var calloutRecord = TextRecord(CalloutKind, page, callout.Box, callout.Text, Style(callout.Content));
                calloutRecord.Tips = Tips(callout);
                calloutRecord.Thickness = callout.Thickness;
                PaintBorder(calloutRecord, callout.BorderColor);
                PaintFill(calloutRecord, callout.FillColor);
                calloutRecord.FillOpacity = callout.FillOpacity;
                return calloutRecord;
            case StampMarkup stamp:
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
                highlightRecord.Opacity = highlight.Opacity;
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

    private static PlacedSurfaceMarkup Placed(ItemRecord record)
    {
        if (record.Page < 1)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        IMarkup markup = record.Kind switch
        {
            RectangleKind => new RectangleMarkup(Corner(Bounds(record), end: false), Corner(Bounds(record), end: true), FilledStroke(record)),
            LineKind => new LineMarkup(Point(record.X, record.Y), Point(record.X2, record.Y2), Stroke(record)),
            ArrowKind => new ArrowMarkup(Point(record.X, record.Y), Point(record.X2, record.Y2), ArrowStroke(record)),
            CloudKind => CloudMarkup.Restore(Vertices(record), CloudStroke(record)),
            TextBoxKind => TextBoxMarkup.Restore(Bounds(record), TextBoxStyle(record), record.Text ?? string.Empty),
            TypewriterKind => TypewriterMarkup.Restore(Point(record.X, record.Y), Text(record), record.Text ?? string.Empty),
            CalloutKind => CalloutMarkup.Restore(
                Bounds(record),
                Tips(record),
                Text(record),
                new SurfaceCallout(Border(record), Text(record).Color, Fill(record), FillOpacity(record), CalloutThickness(record)),
                record.Text ?? string.Empty),
            StampKind => StampMarkup.Restore(Bounds(record), RequiredPdf(record), Rotation(record)),
            HighlightKind => HighlightMarkup.Restore(ReadBands(record), Ink(record), HighlightOpacity(record)),
            StrikeThroughKind => StrikeThroughMarkup.Restore(ReadBands(record), Stroke(record)),
            _ => throw new InvalidDataException("The saved markup is invalid.")
        };
        return new PlacedSurfaceMarkup(record.Page, markup);
    }

    private static ItemRecord CloudRecord(int page, CloudMarkup cloud)
    {
        var record = FilledStrokeRecord(CloudKind, page, new Rect(), cloud.Stroke);
        record.Vertices = WrittenVertices(cloud);
        record.Scallop = cloud.Scallop;
        record.Invert = cloud.Invert;
        return record;
    }

    private static ItemRecord ArrowRecord(int page, ArrowMarkup arrow)
    {
        var record = SegmentRecord(ArrowKind, page, arrow.Start, arrow.End, arrow.Color, arrow.Thickness);
        record.ArrowSize = arrow.ArrowSize;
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

    private static ItemRecord FilledStrokeRecord(string kind, int page, Rect bounds, SurfaceStroke stroke)
    {
        var record = StrokeRecord(kind, page, bounds, stroke.Color, stroke.Thickness);
        PaintFill(record, stroke.Fill);
        record.FillOpacity = stroke.FillOpacity;
        return record;
    }

    private static ItemRecord TextRecord(string kind, int page, Rect bounds, string text, SurfaceText style)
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
            FontFamily = style.FontFamily,
            FontSize = style.FontSize,
            Bold = style.Bold,
            Italic = style.Italic,
            Underline = style.Underline,
            HorizontalAlignment = style.HorizontalAlignment.ToString(),
            VerticalAlignment = style.VerticalAlignment.ToString()
        };
        Paint(record, style.Color);
        return record;
    }

    private static SurfaceText Style(TextContent content)
    {
        return Style(content, SurfaceText.FallbackFill, SurfaceText.FallbackFillOpacity, SurfaceText.FallbackThickness);
    }

    private static SurfaceText Style(TextContent content, Color fill, double fillOpacity, double thickness)
    {
        return new SurfaceText
        {
            FontFamily = content.FontFamily,
            FontSize = content.FontSize,
            Color = content.Color,
            Bold = content.Bold,
            Italic = content.Italic,
            Underline = content.Underline,
            HorizontalAlignment = content.HorizontalAlignment,
            VerticalAlignment = content.VerticalAlignment,
            Fill = fill,
            FillOpacity = fillOpacity,
            Thickness = thickness,
            Border = content.Color
        };
    }

    private static List<PointRecord> Tips(CalloutMarkup callout)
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

    private static SurfaceStroke ArrowStroke(ItemRecord record)
    {
        var stroke = Stroke(record);
        var arrowSize = record.ArrowSize is double stored && SurfaceStroke.IsArrowSize(stored)
            ? stored
            : SurfaceStroke.FallbackArrowSize;
        return new SurfaceStroke
        {
            Color = stroke.Color,
            Thickness = stroke.Thickness,
            Fill = stroke.Fill,
            FillOpacity = stroke.FillOpacity,
            Scallop = stroke.Scallop,
            ArrowSize = arrowSize,
            Invert = stroke.Invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
    }

    private static SurfaceStroke FilledStroke(ItemRecord record)
    {
        if (!SurfaceStroke.IsThickness(record.Thickness))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new SurfaceStroke(Ink(record), record.Thickness, Fill(record), FillOpacity(record));
    }

    private static SurfaceStroke CloudStroke(ItemRecord record)
    {
        var scallop = record.Scallop is double stored && SurfaceStroke.IsScallop(stored)
            ? stored
            : SurfaceStroke.FallbackScallop;
        var stroke = FilledStroke(record);
        var invert = record.Invert ?? SurfaceStroke.FallbackInvert;
        return new SurfaceStroke
        {
            Color = stroke.Color,
            Thickness = stroke.Thickness,
            Fill = stroke.Fill,
            FillOpacity = stroke.FillOpacity,
            Scallop = scallop,
            ArrowSize = stroke.ArrowSize,
            Invert = invert,
            Rectangle = SurfaceStroke.FallbackRectangle
        };
    }

    private static SurfaceText Text(ItemRecord record)
    {
        if (string.IsNullOrWhiteSpace(record.FontFamily) || !SurfaceText.IsFontSize(record.FontSize))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new SurfaceText
        {
            FontFamily = record.FontFamily,
            FontSize = record.FontSize,
            Color = Ink(record),
            Bold = record.Bold,
            Italic = record.Italic,
            Underline = record.Underline,
            HorizontalAlignment = SurfaceAlignment.ReadHorizontal(record.HorizontalAlignment),
            VerticalAlignment = SurfaceAlignment.ReadVertical(record.VerticalAlignment),
            Fill = SurfaceText.FallbackFill,
            FillOpacity = SurfaceText.FallbackFillOpacity,
            Thickness = SurfaceText.FallbackThickness,
            Border = Ink(record)
        };
    }

    private static SurfaceText TextBoxStyle(ItemRecord record)
    {
        var text = Text(record);
        var thickness = SurfaceStroke.IsThickness(record.Thickness) ? record.Thickness : SurfaceText.FallbackThickness;
        var border = record.BorderSet == true ? Border(record) : text.Color;
        return new SurfaceText
        {
            FontFamily = text.FontFamily,
            FontSize = text.FontSize,
            Color = text.Color,
            Bold = text.Bold,
            Italic = text.Italic,
            Underline = text.Underline,
            HorizontalAlignment = text.HorizontalAlignment,
            VerticalAlignment = text.VerticalAlignment,
            Fill = Fill(record),
            FillOpacity = FillOpacity(record),
            Thickness = thickness,
            Border = border
        };
    }

    private static double CalloutThickness(ItemRecord record)
    {
        return SurfaceStroke.IsThickness(record.Thickness) ? record.Thickness : SurfaceCallout.FallbackThickness;
    }

    private static double HighlightOpacity(ItemRecord record)
    {
        if (record.Opacity is double opacity && SurfaceHighlightDefaults.IsOpacity(opacity))
        {
            return opacity;
        }

        return SurfaceHighlightDefaults.FallbackOpacity;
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

        public double? Opacity { get; set; }

        public double? Scallop { get; set; }

        public double? ArrowSize { get; set; }

        public bool? Invert { get; set; }

        public bool Bold { get; set; }

        public bool Italic { get; set; }

        public bool Underline { get; set; }

        public string? HorizontalAlignment { get; set; }

        public string? VerticalAlignment { get; set; }

        public double Rotation { get; set; }

        public bool? BorderSet { get; set; }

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
