using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PdfViewer;

internal sealed class DocumentTab : Border
{
    private readonly TextBlock _title;
    private readonly TextBlock _dirty;
    private readonly Button _close;

    public DocumentTab(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Session = session;
        _title = new TextBlock
        {
            Text = Title(session),
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = ThemeSize("App.ChromeFontSize")
        };
        _dirty = new TextBlock
        {
            Text = "*",
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = ThemeSize("App.ChromeFontSize"),
            Margin = ThemeThickness("App.ItemMargin"),
            Visibility = Visibility.Collapsed
        };
        _close = new Button
        {
            Content = "×",
            Width = ThemeSize("App.CloseButtonSize"),
            Height = ThemeSize("App.CloseButtonSize"),
            Margin = ThemeThickness("App.CloseButtonMargin"),
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            Background = ThemeBrush("App.CloseButtonBackground"),
            Foreground = ThemeBrush("App.CloseButtonForeground"),
            FontSize = ThemeSize("App.ChromeFontSize"),
            VerticalAlignment = VerticalAlignment.Center,
            Focusable = false,
            Template = CloseTemplate()
        };
        _close.Click += OnClose;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_title);
        row.Children.Add(_dirty);
        row.Children.Add(_close);
        Child = row;
        Padding = ThemeThickness("App.BarPadding");
        BorderBrush = ThemeBrush("App.Border");
        BorderThickness = ThemeThickness("App.PaneTabBorder");
        Height = ThemeSize("App.NavControlHeight") + ThemeThickness("App.BarPadding").Top + ThemeThickness("App.BarPadding").Bottom;
        MouseLeftButtonDown += OnPick;
        Refresh();
    }

    public DocumentSession Session { get; }

    public event EventHandler? Picked;

    public event EventHandler? Closed;

    public void Apply(bool active)
    {
        Background = ThemeBrush(active ? "App.ActiveTool" : "App.ToolBackground");
        Refresh();
    }

    public void Refresh()
    {
        _dirty.Visibility = Session.IsDirty ? Visibility.Visible : Visibility.Collapsed;
        _title.Text = Title(Session);
    }

    public void Detach()
    {
        _close.Click -= OnClose;
        MouseLeftButtonDown -= OnPick;
    }

    private void OnPick(object sender, MouseButtonEventArgs e)
    {
        Picked?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Closed?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private static ControlTemplate CloseTemplate()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        return new ControlTemplate(typeof(Button)) { VisualTree = presenter };
    }

    private static string Title(DocumentSession session)
    {
        if (string.IsNullOrWhiteSpace(session.Path))
        {
            return "Document";
        }

        var name = Path.GetFileName(session.Path);
        return string.IsNullOrWhiteSpace(name) ? "Document" : name;
    }

    private double ThemeSize(string key)
    {
        return (double)Theme(key);
    }

    private Thickness ThemeThickness(string key)
    {
        return (Thickness)Theme(key);
    }

    private Brush ThemeBrush(string key)
    {
        return (Brush)Theme(key);
    }

    private object Theme(string key)
    {
        if (TryFindResource(key) is object local)
        {
            return local;
        }

        return Application.Current.FindResource(key);
    }
}
