using System.IO;
using System.Windows;
using System.Windows.Media;
using Common.Core;
using PdfViewer;
using Xunit;

namespace PdfViewer.Tests;

public sealed class SurfaceTextDefaultsTests
{
    [Fact]
    public async Task Typewriter_defaults_round_trip_through_the_store()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var written = new SurfaceText
            {
                FontFamily = SurfaceText.FallbackFamily,
                FontSize = 18,
                Color = Colors.Red,
                Bold = true,
                Italic = true,
                Underline = true,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Fill = SurfaceText.FallbackFill,
                FillOpacity = SurfaceText.FallbackFillOpacity,
                Thickness = SurfaceText.FallbackThickness,
                Border = Colors.Red
            };
            await SurfaceTextDefaults.SaveAsync(store, SurfaceToolKind.Typewriter, written);

            var loaded = await SurfaceTextDefaults.LoadAsync(new UIPersistence(path), SurfaceToolKind.Typewriter);
            Assert.Equal(18, loaded.FontSize);
            Assert.Equal(Colors.Red, loaded.Color);
            Assert.True(loaded.Bold);
            Assert.True(loaded.Italic);
            Assert.True(loaded.Underline);
            Assert.Equal(HorizontalAlignment.Right, loaded.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Center, loaded.VerticalAlignment);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Text_box_defaults_round_trip_fill_border_and_thickness()
    {
        var path = NewPath();
        try
        {
            var store = new UIPersistence(path);
            var written = new SurfaceText
            {
                FontFamily = SurfaceText.FallbackFamily,
                FontSize = 16,
                Color = Colors.Blue,
                Bold = true,
                Italic = false,
                Underline = true,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Fill = Colors.Aqua,
                FillOpacity = 30,
                Thickness = 5,
                Border = Colors.Green
            };
            await SurfaceTextDefaults.SaveAsync(store, SurfaceToolKind.TextBox, written);

            var loaded = await SurfaceTextDefaults.LoadAsync(new UIPersistence(path), SurfaceToolKind.TextBox);
            Assert.Equal(16, loaded.FontSize);
            Assert.Equal(Colors.Blue, loaded.Color);
            Assert.True(loaded.Bold);
            Assert.False(loaded.Italic);
            Assert.True(loaded.Underline);
            Assert.Equal(HorizontalAlignment.Center, loaded.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, loaded.VerticalAlignment);
            Assert.Equal(Colors.Aqua, loaded.Fill);
            Assert.Equal(30, loaded.FillOpacity);
            Assert.Equal(5, loaded.Thickness);
            Assert.Equal(Colors.Green, loaded.Border);
        }
        finally
        {
            Delete(path);
        }
    }

    [Fact]
    public async Task Tool_defaults_setters_write_typewriter_and_text_box_properties()
    {
        var typewriterPath = NewPath();
        var textBoxPath = NewPath();
        try
        {
            var typewriter = await SurfaceToolDefaults.OpenAsync(new UIPersistence(typewriterPath), SurfaceToolKind.Typewriter);
            await typewriter.SetTextAsync(20, Colors.Orange);
            await typewriter.SetTextStyleAsync(true, true, false, HorizontalAlignment.Center, VerticalAlignment.Top);

            var loadedTypewriter = await SurfaceToolDefaults.OpenAsync(new UIPersistence(typewriterPath), SurfaceToolKind.Typewriter);
            Assert.Equal(20, loadedTypewriter.FontSize);
            Assert.Equal(Colors.Orange, loadedTypewriter.Color);
            Assert.True(loadedTypewriter.Text.Bold);
            Assert.True(loadedTypewriter.Text.Italic);
            Assert.False(loadedTypewriter.Text.Underline);
            Assert.Equal(HorizontalAlignment.Center, loadedTypewriter.Text.HorizontalAlignment);

            var textBox = await SurfaceToolDefaults.OpenAsync(new UIPersistence(textBoxPath), SurfaceToolKind.TextBox);
            await textBox.SetTextAsync(14, Colors.Purple);
            await textBox.SetTextStyleAsync(false, true, true, HorizontalAlignment.Right, VerticalAlignment.Bottom);
            await textBox.SetFillAsync(Colors.Yellow, 40);
            await textBox.SetTextThicknessAsync(3);
            await textBox.SetTextBorderAsync(Colors.Navy);

            var loadedTextBox = await SurfaceToolDefaults.OpenAsync(new UIPersistence(textBoxPath), SurfaceToolKind.TextBox);
            Assert.Equal(14, loadedTextBox.FontSize);
            Assert.Equal(Colors.Purple, loadedTextBox.Color);
            Assert.False(loadedTextBox.Text.Bold);
            Assert.True(loadedTextBox.Text.Italic);
            Assert.True(loadedTextBox.Text.Underline);
            Assert.Equal(HorizontalAlignment.Right, loadedTextBox.Text.HorizontalAlignment);
            Assert.Equal(VerticalAlignment.Bottom, loadedTextBox.Text.VerticalAlignment);
            Assert.Equal(Colors.Yellow, loadedTextBox.Text.Fill);
            Assert.Equal(40, loadedTextBox.Text.FillOpacity);
            Assert.Equal(3, loadedTextBox.Text.Thickness);
            Assert.Equal(Colors.Navy, loadedTextBox.Text.Border);
        }
        finally
        {
            Delete(typewriterPath);
            Delete(textBoxPath);
        }
    }

    private static string NewPath() =>
        Path.Combine(Path.GetTempPath(), "csi-text-" + Guid.NewGuid().ToString("N"), "ui.json");

    private static void Delete(string path)
    {
        var directory = Path.GetDirectoryName(path);
        if (directory is not null && Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
