using System.Windows;
using System.Windows.Controls;
using Common.UI;

namespace PdfViewer.Surface;

internal enum MovePagePlacement
{
    Before,
    After
}

internal sealed class MovePageDialog : Window
{
    private readonly RadioButton _before;
    private readonly RadioButton _after;
    private readonly TextBox _page;
    private readonly Button _ok;

    public MovePageDialog()
    {
        ThemeManager.Apply(Resources);
        DialogFrame.Attach(this);
        Title = "Move page";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "App.Background");
        SetResourceReference(ForegroundProperty, "App.Foreground");
        SetResourceReference(FontSizeProperty, "App.FontSize");

        _before = new RadioButton { Content = "Before", GroupName = "MovePagePlacement", IsChecked = true };
        _after = new RadioButton { Content = "After", GroupName = "MovePagePlacement" };
        _page = DialogFrame.Field();
        _ok = new Button { Content = "OK", IsDefault = true };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.SetResourceReference(MarginProperty, "App.CloseButtonMargin");
        _ok.Click += OnOk;
        cancel.Click += OnCancel;

        var choices = new StackPanel();
        choices.Children.Add(_before);
        choices.Children.Add(_after);

        var pageLabel = new TextBlock { Text = "Page" };
        pageLabel.SetResourceReference(MarginProperty, "App.SectionMargin");

        _page.SetResourceReference(MarginProperty, "App.SectionMargin");

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.SetResourceReference(MarginProperty, "App.SectionMargin");
        buttons.Children.Add(_ok);
        buttons.Children.Add(cancel);

        var root = new StackPanel();
        root.SetResourceReference(MarginProperty, "App.Padding");
        root.Children.Add(choices);
        root.Children.Add(pageLabel);
        root.Children.Add(_page);
        root.Children.Add(buttons);
        Content = root;
    }

    internal RadioButton BeforeChoice => _before;

    internal RadioButton AfterChoice => _after;

    internal TextBox PageText => _page;

    internal Button OkButton => _ok;

    internal MovePagePlacement Placement => _after.IsChecked == true ? MovePagePlacement.After : MovePagePlacement.Before;

    private void OnOk(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
