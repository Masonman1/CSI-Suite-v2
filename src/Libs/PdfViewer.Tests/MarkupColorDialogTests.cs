using System.Windows.Media;
using Xunit;

namespace PdfViewer.Tests;

public sealed class MarkupColorDialogTests
{
    [Fact]
    public void Color_choice_keeps_the_existing_color_dialog()
    {
        using var dialog = MarkupColorDialog.Create(Colors.Blue);
        Assert.True(dialog.FullOpen);
        Assert.Equal(System.Drawing.Color.FromArgb(Colors.Blue.R, Colors.Blue.G, Colors.Blue.B), dialog.Color);
        Assert.Equal(Colors.Blue, MarkupColorDialog.Read(dialog));
    }
}
