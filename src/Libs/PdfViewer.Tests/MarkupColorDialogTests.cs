using System.Windows.Forms;
using System.Windows.Media;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupColorDialogTests
{
    [Fact]
    public void Color_choice_includes_transparent_and_sets_colors_transparent()
    {
        ViewerTestHost.RunSta(() =>
        {
            using var choice = new MarkupColorChoice(Colors.Black);
            var transparent = Assert.IsType<Button>(choice.Controls.Find("Transparent", true)[0]);
            Assert.Equal("Transparent", transparent.Text);
            choice.Show();
            transparent.PerformClick();
            Assert.Equal(Colors.Transparent, choice.Chosen);
            choice.Close();
        });
    }

    [Fact]
    public void Color_choice_keeps_the_existing_color_dialog()
    {
        using var dialog = MarkupColorDialog.Create(Colors.Blue);
        Assert.True(dialog.FullOpen);
        Assert.Equal(System.Drawing.Color.FromArgb(Colors.Blue.R, Colors.Blue.G, Colors.Blue.B), dialog.Color);
        Assert.Equal(Colors.Blue, MarkupColorDialog.Read(dialog));
    }
}
