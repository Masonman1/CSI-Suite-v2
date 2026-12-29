using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using PdfLibrary.Builder;
using PdfLibrary.Structure;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class CropRewriteClipTests
{
    [Fact]
    public void Rewrite_writes_the_rectangular_clip_and_keeps_straddling_text_whole()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Inside", 100, 700, "Helvetica", 12);
                    page.AddText("Straddle", 70, 700, "Helvetica", 12);
                    page.AddText("Outside", 400, 200, "Helvetica", 12);
                })
                .Save(path);

            ViewerTestHost.RunSta(() =>
            {
                var crop = new Rect(
                    new Point(PdfUnits.ToDips(80), PdfUnits.ToDips(792 - 740)),
                    new Point(PdfUnits.ToDips(220), PdfUnits.ToDips(792 - 680)));
                var rewritten = PdfCropRewrite.Rewrite(File.ReadAllBytes(path), 1, crop);
                using var document = PdfDocument.Load(new MemoryStream(rewritten), leaveOpen: false);
                var page = document.GetPage(0)!;
                var media = page.GetMediaBox();
                var cropBox = page.GetCropBox();
                Assert.Equal(80, media.X1, 1);
                Assert.Equal(680, media.Y1, 1);
                Assert.Equal(PdfUnits.ToPoints(crop.Width), media.Width, 1);
                Assert.Equal(PdfUnits.ToPoints(crop.Height), media.Height, 1);
                Assert.Equal(media.X1, cropBox.X1, 1);
                Assert.Equal(media.Y1, cropBox.Y1, 1);
                Assert.Equal(media.X2, cropBox.X2, 1);
                Assert.Equal(media.Y2, cropBox.Y2, 1);

                var content = PageContent(rewritten);
                Assert.Matches(@"\bre\s+W\*? n", content);
                Assert.Contains(
                    media.X1.ToString("0") + " " + media.Y1.ToString("0") + " " + media.Width.ToString("0") + " " + media.Height.ToString("0") + " re",
                    content.Replace(".00", string.Empty, StringComparison.Ordinal));

                var text = page.ExtractText();
                Assert.Contains("Inside", text);
                Assert.Contains("Straddle", text);
                var (_, fragments) = page.ExtractTextWithFragments();
                var straddling = Assert.Single(fragments, item => item.Text.Contains("Straddle", StringComparison.Ordinal));
                Assert.Equal("Straddle", straddling.Text);
                Assert.True(straddling.X < media.X1, "The straddling text stayed whole and still starts left of the crop.");
                AssertWholeStraddle(rewritten, media.X1);
                Assert.DoesNotContain("AutoCAD", Encoding.Latin1.GetString(rewritten), StringComparison.OrdinalIgnoreCase);
            });
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static string PageContent(byte[] pdf)
    {
        var text = Encoding.Latin1.GetString(pdf);
        var decoded = new StringBuilder();
        foreach (var objectNumber in RewrittenPdfPage.ContentRefs(pdf))
        {
            decoded.Append(DecodeStream(text, objectNumber));
            decoded.Append('\n');
        }

        return decoded.ToString();
    }

    private static string DecodeStream(string pdf, string objectNumber)
    {
        var match = Regex.Match(
            pdf,
            @"(?m)^" + objectNumber + @" 0 obj\s*<<(.*?)>>\s*stream\r?\n(.*?)\r?\nendstream",
            RegexOptions.Singleline);
        Assert.True(match.Success);
        var raw = Encoding.Latin1.GetBytes(match.Groups[2].Value);
        if (!match.Groups[1].Value.Contains("/FlateDecode", StringComparison.Ordinal))
        {
            return Encoding.Latin1.GetString(raw);
        }

        using var input = new MemoryStream(raw);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return Encoding.Latin1.GetString(output.ToArray());
    }

    private static void AssertWholeStraddle(byte[] pdf, double cropLeft)
    {
        var straddling = 0;
        foreach (var bounds in RewrittenPdfPage.ObjectBounds(pdf))
        {
            if (bounds.Left < cropLeft && bounds.Right > cropLeft)
            {
                straddling++;
                Assert.True(bounds.Right - bounds.Left > 20, "The straddling text object kept its full width.");
            }
        }

        Assert.Equal(1, straddling);
    }
}
