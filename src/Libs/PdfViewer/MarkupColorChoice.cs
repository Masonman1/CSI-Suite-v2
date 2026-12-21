using System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;
using MediaColors = System.Windows.Media.Colors;

namespace PdfViewer;

internal sealed class MarkupColorChoice : Form
{
    private readonly Button _transparent;
    private readonly Button _choose;

    public MarkupColorChoice(MediaColor current)
    {
        Chosen = current;
        Text = "Color";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        var layout = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };
        _transparent = new Button
        {
            Name = "Transparent",
            Text = "Transparent",
            AutoSize = true,
        };
        _choose = new Button
        {
            Name = "Choose",
            Text = "Choose",
            AutoSize = true,
        };
        _transparent.Click += OnTransparent;
        _choose.Click += OnChoose;
        layout.Controls.Add(_transparent);
        layout.Controls.Add(_choose);
        Controls.Add(layout);
        AcceptButton = current.A == 0 ? _transparent : _choose;
    }

    public MediaColor Chosen { get; private set; }

    public void PickTransparent()
    {
        Chosen = MediaColors.Transparent;
        DialogResult = DialogResult.OK;
    }

    public void Pick(MediaColor color)
    {
        Chosen = MediaColor.FromRgb(color.R, color.G, color.B);
        DialogResult = DialogResult.OK;
    }

    private void OnTransparent(object? sender, EventArgs e)
    {
        PickTransparent();
    }

    private void OnChoose(object? sender, EventArgs e)
    {
        using var dialog = MarkupColorDialog.Create(Chosen.A == 0 ? MediaColors.White : Chosen);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        Pick(MarkupColorDialog.Read(dialog));
    }
}
