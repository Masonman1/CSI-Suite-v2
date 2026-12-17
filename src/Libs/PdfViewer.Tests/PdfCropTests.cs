using System.IO;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PDFiumCore;
using Xunit;

namespace PdfViewer.Tests;

public sealed class PdfCropTests
{
    private const int WmMouseMove = 0x0200;
    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;
    private const int MkLeft = 0x0001;
    private const float BoxTolerance = 0.01f;

    private static readonly Rect Selection = new(32, 32, 32, 32);

    private static string SamplePath => Path.Combine(AppContext.BaseDirectory, "sample.pdf");

    [Fact]
    public void CreateCroppedPdf_sets_mediabox_to_the_selection()
    {
        UseFixture((control, _) =>
        {
            var info = Inspect(control.CreateCroppedPdf(Selection));
            Assert.Equal(1, info.Pages);
            AssertNear(info.Left, 0);
            AssertNear(info.Bottom, 0);
            AssertNear(info.Right, 24);
            AssertNear(info.Top, 24);
            Assert.NotEqual(72f, info.Right);
        });
    }

    [Fact]
    public void CreateCroppedPdf_discards_content_outside_the_selection()
    {
        UseFixture((control, _) =>
        {
            var pdf = control.CreateCroppedPdf(Selection);
            var info = Inspect(pdf);
            Assert.Equal(2, info.Objects);

            var image = Render(pdf);
            Assert.Equal(32, image.Width);
            Assert.Equal(32, image.Height);
            var green = Pixel(image, 2, 2);
            Assert.True(green.G > 200 && green.R < 20 && green.B < 20, $"green={green}");
            var blue = Pixel(image, 12, 20);
            Assert.True(blue.B > 200 && blue.R < 20 && blue.G < 20, $"blue={blue}");
            Assert.False(HasRed(image));
        });
    }

    [Fact]
    public void CreateCroppedPdf_is_smaller_than_the_source()
    {
        UseFixture((control, source) =>
        {
            var cropped = control.CreateCroppedPdf(Selection);
            Assert.True(cropped.Length < source.Length, $"cropped={cropped.Length} source={source.Length}");
        });
    }

    [Fact]
    public void Enter_raises_cropped_pdf_with_matching_mediabox()
    {
        RunShown(control =>
        {
            var window = Window.GetWindow(control)!;
            byte[]? pdf = null;
            Rect? confirmed = null;
            control.CropConfirmed += (_, rect) => confirmed = rect;
            control.CropCompleted += (_, bytes) => pdf = bytes;
            control.BeginCrop();
            Drag(window, control.PageImage, new Point(20, 30), new Point(60, 70));
            RaiseKey(control, Key.Enter);

            var rect = Assert.IsType<Rect>(confirmed);
            Assert.Equal(new Rect(20, 30, 40, 40), rect);
            var info = Inspect(Assert.IsType<byte[]>(pdf));
            Assert.Equal(1, info.Pages);
            AssertNear(info.Left, 0);
            AssertNear(info.Bottom, 0);
            AssertNear(info.Right, 30);
            AssertNear(info.Top, 30);
        });
    }

    [Fact]
    public void CreateCroppedPdf_keeps_an_image_inside_the_selection()
    {
        UsePdf(ImagePdf(), control =>
        {
            var image = Render(control.CreateCroppedPdf(Selection));
            var red = Pixel(image, 2, 2);
            Assert.True(red.R > 200 && red.G < 40 && red.B < 40, $"red={red}");
            Assert.False(HasBlue(image));
        });
    }

    [Fact]
    public void CreateCroppedPdf_rejects_empty_missing_rotated_and_closed_documents()
    {
        RunSta(() =>
        {
            using var control = new PdfViewerControl();
            Assert.Throws<InvalidOperationException>(() => control.CreateCroppedPdf(Selection));

            control.Load(SamplePath);
            Assert.Throws<ArgumentOutOfRangeException>(() => control.CreateCroppedPdf(new Rect(0, 0, 0, 10)));
            Assert.Throws<ArgumentOutOfRangeException>(() => control.CreateCroppedPdf(new Rect(200, 200, 10, 10)));
            control.Dispose();
            Assert.Throws<ObjectDisposedException>(() => control.CreateCroppedPdf(Selection));
        });

        UsePdf(BuildPdf("1 0 0 rg\n0 0 10 10 re f\n", rotate: 90), control =>
        {
            Assert.Throws<InvalidOperationException>(() => control.CreateCroppedPdf(Selection));
        });
    }

    private static void UseFixture(Action<PdfViewerControl, byte[]> action)
    {
        UsePdf(BuildFixture(), (control, pdf) => action(control, pdf));
    }

    private static void UsePdf(byte[] pdf, Action<PdfViewerControl, byte[]> action)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            RunSta(() =>
            {
                using var control = new PdfViewerControl();
                control.Load(path);
                action(control, pdf);
            });
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void UsePdf(byte[] pdf, Action<PdfViewerControl> action)
    {
        UsePdf(pdf, (control, _) => action(control));
    }

    private static byte[] BuildFixture()
    {
        var content = new StringBuilder();
        content.Append("1 0 0 rg\n0 0 10 10 re f\n");
        content.Append("0 1 0 rg\n24 44 4 4 re f\n");
        content.Append("0 0 1 rg\n30 30 6 6 re f\n");
        content.Append("1 0 0 rg\n");
        for (var i = 0; i < 4000; i++)
        {
            content.Append("0 0 2 2 re f\n");
        }

        return BuildPdf(content.ToString());
    }

    private static byte[] ImagePdf()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(new PdfSize(72, 72), page =>
                {
                    page.AddImage(RedJpeg(), 24, 44, 4, 4);
                    page.AddRectangle(0, 0, 10, 10, PdfColor.FromRgb(0, 0, 1), null, 0);
                })
                .Save(path);
            return File.ReadAllBytes(path);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static byte[] RedJpeg()
    {
        var pixels = new byte[16 * 16 * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 0;
            pixels[i + 1] = 0;
            pixels[i + 2] = 255;
            pixels[i + 3] = 255;
        }

        var source = BitmapSource.Create(16, 16, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Bgra32, null, pixels, 16 * 4);
        source.Freeze();
        var encoder = new JpegBitmapEncoder { QualityLevel = 100 };
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static byte[] BuildPdf(string content, int rotate = 0)
    {
        var rotateEntry = rotate == 0 ? string.Empty : $" /Rotate {rotate}";
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Count 1 /Kids [3 0 R] >>",
            $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 72 72]{rotateEntry} /Contents 4 0 R >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}endstream"
        };

        var builder = new StringBuilder();
        builder.Append("%PDF-1.4\n");
        var offsets = new int[objects.Length];
        for (var i = 0; i < objects.Length; i++)
        {
            offsets[i] = Encoding.ASCII.GetByteCount(builder.ToString());
            builder.Append(i + 1);
            builder.Append(" 0 obj\n");
            builder.Append(objects[i]);
            builder.Append("\nendobj\n");
        }

        var xref = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append("xref\n0 ");
        builder.Append(objects.Length + 1);
        builder.Append("\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            builder.Append(offset.ToString("D10"));
            builder.Append(" 00000 n \n");
        }

        builder.Append("trailer\n<< /Size ");
        builder.Append(objects.Length + 1);
        builder.Append(" /Root 1 0 R >>\nstartxref\n");
        builder.Append(xref);
        builder.Append("\n%%EOF\n");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }

    private readonly record struct PageInfo(int Pages, int Objects, float Left, float Bottom, float Right, float Top);

    private static PageInfo Inspect(byte[] pdf)
    {
        var pin = GCHandle.Alloc(pdf, GCHandleType.Pinned);
        FpdfDocumentT? document = null;
        FpdfPageT? page = null;
        try
        {
            document = fpdfview.FPDF_LoadMemDocument(pin.AddrOfPinnedObject(), pdf.Length, null)
                ?? throw new InvalidDataException("The cropped PDF could not be loaded.");
            page = fpdfview.FPDF_LoadPage(document, 0)
                ?? throw new InvalidDataException("The cropped page could not be loaded.");
            float left = 0;
            float bottom = 0;
            float right = 0;
            float top = 0;
            if (fpdf_transformpage.FPDFPageGetMediaBox(page, ref left, ref bottom, ref right, ref top) == 0)
            {
                throw new InvalidDataException("The cropped page has no MediaBox.");
            }

            return new PageInfo(
                fpdfview.FPDF_GetPageCount(document),
                fpdf_edit.FPDFPageCountObjects(page),
                left,
                bottom,
                right,
                top);
        }
        finally
        {
            if (page is not null)
            {
                fpdfview.FPDF_ClosePage(page);
            }

            if (document is not null)
            {
                fpdfview.FPDF_CloseDocument(document);
            }

            pin.Free();
        }
    }

    private readonly record struct PagePixels(int Width, int Height, byte[] Pixels);

    private static PagePixels Render(byte[] pdf)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(path, pdf);
        try
        {
            using var page = new VectorPage();
            page.Open(path);
            if (!page.TryPage(1, out var drawing, out var size) || drawing.Drawing is null)
            {
                throw new InvalidDataException("The cropped page could not be drawn.");
            }

            var width = (int)Math.Ceiling(size.Width);
            var height = (int)Math.Ceiling(size.Height);
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawDrawing(drawing.Drawing);
            }

            var bitmap = new RenderTargetBitmap(width, height, PdfUnits.DipPerInch, PdfUnits.DipPerInch, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(pixels, width * 4, 0);
            return new PagePixels(width, height, pixels);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static (byte B, byte G, byte R, byte A) Pixel(PagePixels image, int x, int y)
    {
        var index = ((y * image.Width) + x) * 4;
        return (image.Pixels[index], image.Pixels[index + 1], image.Pixels[index + 2], image.Pixels[index + 3]);
    }

    private static bool HasBlue(PagePixels image)
    {
        for (var i = 0; i < image.Pixels.Length; i += 4)
        {
            var blue = image.Pixels[i];
            var green = image.Pixels[i + 1];
            var red = image.Pixels[i + 2];
            if (blue > 200 && red < 40 && green < 40)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasRed(PagePixels image)
    {
        for (var i = 0; i < image.Pixels.Length; i += 4)
        {
            var blue = image.Pixels[i];
            var green = image.Pixels[i + 1];
            var red = image.Pixels[i + 2];
            if (red > 200 && green < 40 && blue < 40)
            {
                return true;
            }
        }

        return false;
    }

    private static void AssertNear(float actual, float expected)
    {
        Assert.True(Math.Abs(actual - expected) <= BoxTolerance, $"expected {expected} but was {actual}");
    }

    private static void RunShown(Action<PdfViewerControl> action)
    {
        RunSta(() =>
        {
            var control = new PdfViewerControl();
            Window? window = null;
            GetCursorPos(out var savedCursor);
            try
            {
                control.Load(SamplePath);
                window = ShowForPointer(control);
                action(control);
            }
            finally
            {
                SetCursorPos(savedCursor.X, savedCursor.Y);
                window?.Close();
                control.Dispose();
            }
        });
    }

    private static void Drag(Window window, UIElement element, Point from, Point to)
    {
        PostPointer(window, element, from, WmLButtonDown, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmMouseMove, (IntPtr)MkLeft);
        PostPointer(window, element, to, WmLButtonUp, IntPtr.Zero);
    }

    private static void RaiseKey(PdfViewerControl control, Key key)
    {
        var source = PresentationSource.FromVisual(control)
            ?? throw new InvalidOperationException("The viewer is not shown.");
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, Environment.TickCount, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
            Source = control
        };
        control.RaiseEvent(args);
    }

    private static Window ShowForPointer(PdfViewerControl control)
    {
        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            UseLayoutRounding = true,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            Width = 200,
            Height = 200,
            ShowInTaskbar = false,
            Topmost = true,
            Content = control
        };
        window.Show();
        control.UpdateLayout();
        if (control.PageCount > 0)
        {
            ViewerTestHost.Until(() => control.PageImage.Source is not null);
        }

        return window;
    }

    private static void PostPointer(Window window, UIElement element, Point point, int message, IntPtr wParam)
    {
        var screen = element.PointToScreen(point);
        SetCursorPos((int)Math.Round(screen.X), (int)Math.Round(screen.Y));

        var source = (HwndSource)PresentationSource.FromVisual(window)!;
        var inWindow = element.TranslatePoint(point, window);
        var device = source.CompositionTarget!.TransformToDevice.Transform(inWindow);
        var x = (int)Math.Round(device.X);
        var y = (int)Math.Round(device.Y);
        var lParam = (IntPtr)((y << 16) | (x & 0xFFFF));
        PostMessage(source.Handle, message, wParam, lParam);

        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    private static void RunSta(Action action)
    {
        Common.UI.Tests.ThemeManagerTests.EnsurePack();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                ViewerTestHost.UseDipInput();
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }
}
