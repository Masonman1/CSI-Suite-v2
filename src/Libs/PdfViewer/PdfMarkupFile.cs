using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PdfViewer;

internal static class PdfMarkupFile
{
    private const string EntryName = "CSIMarkups";
    private const string PayloadName = "Payload";

    public static byte[] Write(byte[] pdf, MarkupStore store)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(store);
        var payload = Payload(store);
        var document = PdfCrossReference.Open(pdf);
        var catalog = document.Dict(document.Root);
        if (payload is null && catalog.Get(EntryName) is null)
        {
            return pdf;
        }

        int? markup = null;
        var objects = new List<PdfObject>();
        if (payload is not null)
        {
            markup = document.Size;
            objects.Add(new PdfObject(markup.Value, ObjectBody(payload)));
        }

        objects.Add(new PdfObject(document.Root, Catalog(catalog, markup)));
        return document.Append(objects);
    }

    public static void ReadInto(byte[] pdf, MarkupStore store)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        ArgumentNullException.ThrowIfNull(store);
        var document = PdfCrossReference.TryOpen(pdf);
        if (document is null)
        {
            Empty(store);
            return;
        }

        if (document.Dict(document.Root).Get(EntryName) is not PdfRef reference)
        {
            Empty(store);
            return;
        }

        if (document.Dict(reference.Number).Get(PayloadName) is not PdfRaw raw)
        {
            throw new InvalidDataException("The saved markup is missing.");
        }

        FileDocument? file;
        try
        {
            file = JsonSerializer.Deserialize<FileDocument>(JsonText(raw.Text));
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The saved markup is invalid.", ex);
        }

        if (file is null)
        {
            throw new InvalidDataException("The saved markup is missing.");
        }

        store.ReplaceAll(
            Strokes(file.Strokes),
            Texts(file.Text),
            Stamps(file.Stamps),
            Callouts(file.Callouts),
            Clouds(file.Clouds));
    }

    private static void Empty(MarkupStore store)
    {
        store.ReplaceAll(
            Array.Empty<PdfMarkup>(),
            Array.Empty<TextMarkup>(),
            Array.Empty<StampMarkup>(),
            Array.Empty<CalloutMarkup>(),
            Array.Empty<CloudMarkup>());
    }

    private static byte[]? Payload(MarkupStore store)
    {
        var strokes = new List<PdfMarkup>();
        var text = new List<TextMarkup>();
        var stamps = new List<StampMarkup>();
        var callouts = new List<CalloutMarkup>();
        var clouds = new List<CloudMarkup>();
        store.CopyTo(strokes, text, stamps, callouts, clouds);
        if (strokes.Count == 0 && text.Count == 0 && stamps.Count == 0 && callouts.Count == 0 && clouds.Count == 0)
        {
            return null;
        }

        var file = new FileDocument
        {
            Strokes = strokes.ConvertAll(StrokeRecordOf),
            Text = text.ConvertAll(TextRecordOf),
            Stamps = stamps.ConvertAll(StampRecordOf),
            Callouts = callouts.ConvertAll(CalloutRecordOf),
            Clouds = clouds.ConvertAll(CloudRecordOf)
        };
        return JsonSerializer.SerializeToUtf8Bytes(file);
    }

    private static string Catalog(PdfDict catalog, int? markup)
    {
        var text = new StringBuilder();
        text.Append("<<");
        foreach (var (name, value) in catalog.Items)
        {
            if (name == EntryName)
            {
                continue;
            }

            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(name));
            text.Append(' ');
            text.Append(PdfTokenReader.Write(value));
        }

        if (markup is int number)
        {
            text.Append(' ');
            text.Append(PdfTokenReader.WriteName(EntryName));
            text.Append(' ');
            text.Append(number.ToString(CultureInfo.InvariantCulture));
            text.Append(" 0 R");
        }

        text.Append(" >>");
        return text.ToString();
    }

    private static string ObjectBody(byte[] json)
    {
        var text = new StringBuilder();
        text.Append("<< ");
        text.Append(PdfTokenReader.WriteName(PayloadName));
        text.Append(' ');
        text.Append(Hex(json));
        text.Append(" >>");
        return text.ToString();
    }

    private static string Hex(byte[] data)
    {
        var text = new StringBuilder(data.Length * 2 + 2);
        text.Append('<');
        foreach (var value in data)
        {
            text.Append(value.ToString("X2", CultureInfo.InvariantCulture));
        }

        text.Append('>');
        return text.ToString();
    }

    private static string JsonText(string raw)
    {
        if (raw.Length < 2 || raw[0] != '<' || raw[^1] != '>')
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        var hex = raw.AsSpan(1, raw.Length - 2);
        var bytes = new byte[hex.Length / 2];
        var count = 0;
        var high = -1;
        foreach (var character in hex)
        {
            if (character is ' ' or '\n' or '\r' or '\t' or '\f')
            {
                continue;
            }

            var nibble = HexValue(character);
            if (high < 0)
            {
                high = nibble;
                continue;
            }

            bytes[count++] = (byte)((high << 4) + nibble);
            high = -1;
        }

        if (high >= 0 || count == 0)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return Encoding.UTF8.GetString(bytes, 0, count);
    }

    private static int HexValue(char character)
    {
        if (character is >= '0' and <= '9')
        {
            return character - '0';
        }

        if (character is >= 'A' and <= 'F')
        {
            return character - 'A' + 10;
        }

        if (character is >= 'a' and <= 'f')
        {
            return character - 'a' + 10;
        }

        throw new InvalidDataException("The saved markup is invalid.");
    }

    private static List<PdfMarkup> Strokes(List<StrokeRecord>? records)
    {
        var list = new List<PdfMarkup>();
        if (records is null)
        {
            return list;
        }

        foreach (var record in records)
        {
            list.Add(StrokeOf(record));
        }

        return list;
    }

    private static List<TextMarkup> Texts(List<TextRecord>? records)
    {
        var list = new List<TextMarkup>();
        if (records is null)
        {
            return list;
        }

        foreach (var record in records)
        {
            list.Add(TextOf(record));
        }

        return list;
    }

    private static List<StampMarkup> Stamps(List<StampRecord>? records)
    {
        var list = new List<StampMarkup>();
        if (records is null)
        {
            return list;
        }

        foreach (var record in records)
        {
            list.Add(StampOf(record));
        }

        return list;
    }

    private static List<CalloutMarkup> Callouts(List<CalloutRecord>? records)
    {
        var list = new List<CalloutMarkup>();
        if (records is null)
        {
            return list;
        }

        foreach (var record in records)
        {
            list.Add(CalloutOf(record));
        }

        return list;
    }

    private static List<CloudMarkup> Clouds(List<CloudRecord>? records)
    {
        var list = new List<CloudMarkup>();
        if (records is null)
        {
            return list;
        }

        foreach (var record in records)
        {
            list.Add(CloudOf(record));
        }

        return list;
    }

    private static StrokeRecord StrokeRecordOf(PdfMarkup markup)
    {
        return new StrokeRecord
        {
            Kind = EnumText(markup.Kind),
            Page = markup.Page,
            Start = Pair(markup.Start),
            End = Pair(markup.End),
            Color = ColorText(markup.Color),
            Thickness = markup.Thickness,
            Opacity = markup.Opacity,
            Ends = EnumText(markup.Ends),
            Head = EnumText(markup.Head),
            HeadSize = markup.HeadSize,
            Glyphs = Quads(markup.Glyphs),
            Free = markup.FreeLine,
            FreeStart = Pair(markup.FreeStart),
            FreeEnd = Pair(markup.FreeEnd)
        };
    }

    private static PdfMarkup StrokeOf(StrokeRecord record)
    {
        return new PdfMarkup(
            EnumOf<MarkupKind>(record.Kind),
            record.Page,
            PointOf(record.Start),
            PointOf(record.End),
            ColorOf(record.Color),
            record.Thickness,
            record.Opacity,
            EnumOf<ArrowEnds>(record.Ends),
            EnumOf<ArrowHead>(record.Head),
            record.HeadSize,
            Rects(record.Glyphs),
            record.Free,
            PointOf(record.FreeStart),
            PointOf(record.FreeEnd));
    }

    private static TextRecord TextRecordOf(TextMarkup markup)
    {
        return new TextRecord
        {
            Kind = EnumText(markup.Kind),
            Page = markup.Page,
            Start = Pair(markup.Start),
            End = Pair(markup.End),
            Text = markup.Text,
            FontSize = markup.FontSize,
            Color = ColorText(markup.Color),
            Style = StyleRecordOf(markup.Style)
        };
    }

    private static TextMarkup TextOf(TextRecord record)
    {
        return new TextMarkup(
            EnumOf<TextMarkupKind>(record.Kind),
            record.Page,
            PointOf(record.Start),
            PointOf(record.End),
            record.Text ?? string.Empty,
            record.FontSize,
            ColorOf(record.Color),
            StyleOf(record.Style));
    }

    private static StampRecord StampRecordOf(StampMarkup markup)
    {
        return new StampRecord
        {
            Page = markup.Page,
            Position = Pair(markup.Position),
            Scale = markup.Scale,
            Placed = markup.PlacedSize is Size placed ? new[] { placed.Width, placed.Height } : null,
            Kind = markup.Kind is StampKind kind ? EnumText(kind) : null,
            Image = markup.Image is null ? null : ImageText(markup.Image),
            Pdf = markup.Pdf is null ? null : Convert.ToBase64String(markup.Pdf)
        };
    }

    private static StampMarkup StampOf(StampRecord record)
    {
        var position = PointOf(record.Position);
        StampMarkup markup;
        if (record.Pdf is string pdfText)
        {
            var pdf = Convert.FromBase64String(pdfText);
            var appearance = StampAppearance.Read(pdf);
            markup = new StampMarkup(pdf, appearance.Image, appearance.Size, record.Page, position, record.Scale);
        }
        else if (record.Image is string imageText)
        {
            markup = new StampMarkup(ImageOf(imageText), record.Page, position, record.Scale);
        }
        else if (record.Kind is string kind)
        {
            markup = new StampMarkup(EnumOf<StampKind>(kind), record.Page, position, record.Scale);
        }
        else
        {
            throw new InvalidDataException("The saved stamp is missing.");
        }

        if (record.Placed is not null)
        {
            markup = markup.WithPlaced(SizeOf(record.Placed));
        }

        return markup;
    }

    private static CalloutRecord CalloutRecordOf(CalloutMarkup markup)
    {
        return new CalloutRecord
        {
            Page = markup.Page,
            Start = Pair(markup.Start),
            End = Pair(markup.End),
            Text = markup.Text,
            FontSize = markup.FontSize,
            Color = ColorText(markup.Color),
            TextColor = ColorText(markup.TextColor),
            FillColor = ColorText(markup.FillColor),
            FillOpacity = markup.FillOpacity,
            Thickness = markup.Thickness,
            Ends = EnumText(markup.Ends),
            Head = EnumText(markup.Head),
            HeadSize = markup.HeadSize,
            Style = StyleRecordOf(markup.Style),
            Leaders = Pairs(markup.Leaders)
        };
    }

    private static CalloutMarkup CalloutOf(CalloutRecord record)
    {
        return new CalloutMarkup(
            record.Page,
            PointOf(record.Start),
            PointOf(record.End),
            record.Text ?? string.Empty,
            record.FontSize,
            ColorOf(record.Color),
            ColorOf(record.TextColor),
            ColorOf(record.FillColor),
            record.FillOpacity,
            record.Thickness,
            EnumOf<ArrowEnds>(record.Ends),
            EnumOf<ArrowHead>(record.Head),
            record.HeadSize,
            StyleOf(record.Style),
            PointsOf(record.Leaders));
    }

    private static CloudRecord CloudRecordOf(CloudMarkup markup)
    {
        return new CloudRecord
        {
            Page = markup.Page,
            Shape = EnumText(markup.Shape),
            Start = Pair(markup.Start),
            End = Pair(markup.End),
            Points = Pairs(markup.Points),
            Color = ColorText(markup.Color),
            Thickness = markup.Thickness,
            Opacity = markup.Opacity
        };
    }

    private static CloudMarkup CloudOf(CloudRecord record)
    {
        var shape = EnumOf<CloudShape>(record.Shape);
        var color = ColorOf(record.Color);
        if (shape == CloudShape.Freeform)
        {
            return CloudMarkup.Freeform(record.Page, PointsOf(record.Points), color, record.Thickness, record.Opacity);
        }

        return CloudMarkup.Rectangular(
            record.Page,
            PointOf(record.Start),
            PointOf(record.End),
            color,
            record.Thickness,
            record.Opacity);
    }

    private static StyleRecord StyleRecordOf(TextStyle style)
    {
        return new StyleRecord
        {
            FontFamily = style.FontFamily,
            Bold = style.Bold,
            Italic = style.Italic,
            Underline = style.Underline,
            Alignment = EnumText(style.Alignment)
        };
    }

    private static TextStyle StyleOf(StyleRecord? record)
    {
        if (record is null || string.IsNullOrWhiteSpace(record.FontFamily) || record.Alignment is null)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        var alignment = EnumOf<TextAlignment>(record.Alignment);
        if (!TextStyle.IsAlignment(alignment))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new TextStyle(record.FontFamily, record.Bold, record.Italic, record.Underline, alignment);
    }

    private static string ImageText(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return Convert.ToBase64String(stream.ToArray());
    }

    private static BitmapSource ImageOf(string text)
    {
        using var stream = new MemoryStream(Convert.FromBase64String(text));
        var frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        frame.Freeze();
        return frame;
    }

    private static string EnumText<T>(T value)
        where T : struct, Enum
    {
        return Enum.GetName(value) ?? throw new InvalidOperationException("The markup value is invalid.");
    }

    private static T EnumOf<T>(string? text)
        where T : struct, Enum
    {
        if (text is null || !Enum.TryParse(text, out T value) || !Enum.IsDefined(value))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return value;
    }

    private static string ColorText(Color color)
    {
        return string.Create(CultureInfo.InvariantCulture, $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}");
    }

    private static Color ColorOf(string? text)
    {
        if (text is null || text.Length != 9 || text[0] != '#'
            || !byte.TryParse(text.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var alpha)
            || !byte.TryParse(text.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var red)
            || !byte.TryParse(text.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var green)
            || !byte.TryParse(text.AsSpan(7, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var blue))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return Color.FromArgb(alpha, red, green, blue);
    }

    private static double[] Pair(Point point)
    {
        return new[] { point.X, point.Y };
    }

    private static Point PointOf(double[]? pair)
    {
        if (pair is null || pair.Length != 2)
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new Point(pair[0], pair[1]);
    }

    private static List<double[]> Pairs(IReadOnlyList<Point> points)
    {
        var list = new List<double[]>(points.Count);
        foreach (var point in points)
        {
            list.Add(Pair(point));
        }

        return list;
    }

    private static Point[] PointsOf(List<double[]>? pairs)
    {
        if (pairs is null)
        {
            return Array.Empty<Point>();
        }

        var points = new Point[pairs.Count];
        for (var index = 0; index < pairs.Count; index++)
        {
            points[index] = PointOf(pairs[index]);
        }

        return points;
    }

    private static List<double[]> Quads(IReadOnlyList<Rect> rects)
    {
        var list = new List<double[]>(rects.Count);
        foreach (var rect in rects)
        {
            list.Add(new[] { rect.X, rect.Y, rect.Width, rect.Height });
        }

        return list;
    }

    private static Rect[] Rects(List<double[]>? rects)
    {
        if (rects is null)
        {
            return Array.Empty<Rect>();
        }

        var list = new Rect[rects.Count];
        for (var index = 0; index < rects.Count; index++)
        {
            var value = rects[index];
            if (value is null || value.Length != 4)
            {
                throw new InvalidDataException("The saved markup is invalid.");
            }

            list[index] = new Rect(value[0], value[1], value[2], value[3]);
        }

        return list;
    }

    private static Size SizeOf(double[] value)
    {
        if (value.Length != 2 || !(value[0] > 0) || !(value[1] > 0))
        {
            throw new InvalidDataException("The saved markup is invalid.");
        }

        return new Size(value[0], value[1]);
    }

    private sealed class FileDocument
    {
        public List<StrokeRecord>? Strokes { get; set; }

        public List<TextRecord>? Text { get; set; }

        public List<StampRecord>? Stamps { get; set; }

        public List<CalloutRecord>? Callouts { get; set; }

        public List<CloudRecord>? Clouds { get; set; }
    }

    private sealed class StrokeRecord
    {
        public string? Kind { get; set; }

        public int Page { get; set; }

        public double[]? Start { get; set; }

        public double[]? End { get; set; }

        public string? Color { get; set; }

        public double Thickness { get; set; }

        public double Opacity { get; set; }

        public string? Ends { get; set; }

        public string? Head { get; set; }

        public double HeadSize { get; set; }

        public List<double[]>? Glyphs { get; set; }

        public bool Free { get; set; }

        public double[]? FreeStart { get; set; }

        public double[]? FreeEnd { get; set; }
    }

    private sealed class TextRecord
    {
        public string? Kind { get; set; }

        public int Page { get; set; }

        public double[]? Start { get; set; }

        public double[]? End { get; set; }

        public string? Text { get; set; }

        public double FontSize { get; set; }

        public string? Color { get; set; }

        public StyleRecord? Style { get; set; }
    }

    private sealed class StampRecord
    {
        public int Page { get; set; }

        public double[]? Position { get; set; }

        public double Scale { get; set; }

        public double[]? Placed { get; set; }

        public string? Kind { get; set; }

        public string? Image { get; set; }

        public string? Pdf { get; set; }
    }

    private sealed class CalloutRecord
    {
        public int Page { get; set; }

        public double[]? Start { get; set; }

        public double[]? End { get; set; }

        public string? Text { get; set; }

        public double FontSize { get; set; }

        public string? Color { get; set; }

        public string? TextColor { get; set; }

        public string? FillColor { get; set; }

        public double FillOpacity { get; set; }

        public double Thickness { get; set; }

        public string? Ends { get; set; }

        public string? Head { get; set; }

        public double HeadSize { get; set; }

        public StyleRecord? Style { get; set; }

        public List<double[]>? Leaders { get; set; }
    }

    private sealed class CloudRecord
    {
        public int Page { get; set; }

        public string? Shape { get; set; }

        public double[]? Start { get; set; }

        public double[]? End { get; set; }

        public List<double[]>? Points { get; set; }

        public string? Color { get; set; }

        public double Thickness { get; set; }

        public double Opacity { get; set; }
    }

    private sealed class StyleRecord
    {
        public string? FontFamily { get; set; }

        public bool Bold { get; set; }

        public bool Italic { get; set; }

        public bool Underline { get; set; }

        public string? Alignment { get; set; }
    }
}
