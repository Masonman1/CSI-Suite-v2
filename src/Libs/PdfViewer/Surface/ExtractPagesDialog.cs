using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Common.UI;

namespace PdfViewer.Surface;

internal enum ExtractPagesChoice
{
    CurrentPage,
    SelectedThumbnails,
    PageRange
}

internal sealed class ExtractPagesDialog : Window
{
    private const int FirstPage = 1;
    private const int ExtendedStyleIndex = -20;
    private const int DialogModalFrame = 0x00000001;
    private const uint NoSize = 0x0001;
    private const uint NoMove = 0x0002;
    private const uint NoZOrder = 0x0004;
    private const uint FrameChanged = 0x0020;

    private readonly int _pageCount;
    private readonly int _currentPage;
    private readonly int[] _selectedPages;
    private readonly RadioButton _current;
    private readonly RadioButton _selected;
    private readonly RadioButton _range;
    private readonly TextBox _rangeText;
    private readonly TextBox _name;
    private readonly Button _ok;

    public ExtractPagesDialog(
        int pageCount,
        int currentPage,
        IReadOnlyList<int> selectedPages,
        ExtractPagesChoice choice)
    {
        ArgumentNullException.ThrowIfNull(selectedPages);
        if (pageCount < FirstPage)
        {
            throw new ArgumentOutOfRangeException(nameof(pageCount));
        }

        _pageCount = pageCount;
        _currentPage = currentPage;
        _selectedPages = CopyPages(selectedPages);
        ThemeManager.Apply(Resources);
        Title = "Extract pages";
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "App.Background");
        SetResourceReference(ForegroundProperty, "App.Foreground");
        SetResourceReference(FontSizeProperty, "App.FontSize");

        _current = new RadioButton { Content = "Current page", GroupName = "ExtractPagesChoice" };
        _selected = new RadioButton { Content = "Selected thumbnails", GroupName = "ExtractPagesChoice" };
        _range = new RadioButton { Content = "Page range", GroupName = "ExtractPagesChoice" };
        _rangeText = Field();
        _name = Field();
        _ok = new Button { Content = "OK", IsDefault = true };
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.SetResourceReference(MarginProperty, "App.CloseButtonMargin");
        _ok.Click += OnOk;
        cancel.Click += OnCancel;
        _current.Checked += OnChoiceChanged;
        _selected.Checked += OnChoiceChanged;
        _range.Checked += OnChoiceChanged;
        _rangeText.TextChanged += OnTextChanged;
        _name.TextChanged += OnTextChanged;

        var choices = new StackPanel();
        choices.Children.Add(_current);
        choices.Children.Add(_selected);
        choices.Children.Add(_range);

        _rangeText.SetResourceReference(MarginProperty, "App.SectionMargin");
        var nameLabel = Label("Name");
        nameLabel.SetResourceReference(MarginProperty, "App.SectionMargin");
        nameLabel.SetResourceReference(WidthProperty, "App.FieldWidth");

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.SetResourceReference(MarginProperty, "App.SectionMargin");
        buttons.Children.Add(_ok);
        buttons.Children.Add(cancel);

        var root = new StackPanel();
        root.SetResourceReference(MarginProperty, "App.Padding");
        root.Children.Add(choices);
        root.Children.Add(_rangeText);
        root.Children.Add(nameLabel);
        root.Children.Add(_name);
        root.Children.Add(buttons);
        Content = root;

        ApplyChoice(choice);
        RefreshOk();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        HideIcon();
    }

    internal RadioButton CurrentChoice => _current;

    internal RadioButton SelectedChoice => _selected;

    internal RadioButton RangeChoice => _range;

    internal TextBox RangeText => _rangeText;

    internal TextBox NameText => _name;

    internal Button OkButton => _ok;

    internal ExtractPagesChoice Choice
    {
        get
        {
            if (_selected.IsChecked == true)
            {
                return ExtractPagesChoice.SelectedThumbnails;
            }

            if (_range.IsChecked == true)
            {
                return ExtractPagesChoice.PageRange;
            }

            return ExtractPagesChoice.CurrentPage;
        }
    }

    internal string DocumentName => _name.Text.Trim();

    internal bool TryPages(out int[] pages)
    {
        return TryResolve(Choice, _pageCount, _currentPage, _selectedPages, _rangeText.Text, out pages);
    }

    internal static bool TryParse(string text, int pageCount, out int[] pages)
    {
        pages = [];
        if (pageCount < FirstPage || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var found = new List<int>();
        foreach (var token in text.Split(','))
        {
            var part = token.Trim();
            if (part.Length == 0)
            {
                return false;
            }

            var dash = part.IndexOf('-');
            if (dash < 0)
            {
                if (!TryPage(part, pageCount, out var page))
                {
                    return false;
                }

                found.Add(page);
                continue;
            }

            if (dash == 0 || dash == part.Length - 1 || part.IndexOf('-', dash + 1) >= 0)
            {
                return false;
            }

            if (!TryPage(part[..dash], pageCount, out var start) || !TryPage(part[(dash + 1)..], pageCount, out var end) || start > end)
            {
                return false;
            }

            for (var page = start; page <= end; page++)
            {
                found.Add(page);
            }
        }

        if (found.Count == 0)
        {
            return false;
        }

        pages = DocumentOrder(found);
        return true;
    }

    internal static int[] DocumentOrder(IEnumerable<int> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var found = new SortedSet<int>();
        foreach (var page in pages)
        {
            found.Add(page);
        }

        return [.. found];
    }

    internal static bool TryResolve(
        ExtractPagesChoice choice,
        int pageCount,
        int currentPage,
        IReadOnlyList<int> selectedPages,
        string rangeText,
        out int[] pages)
    {
        ArgumentNullException.ThrowIfNull(selectedPages);
        pages = [];
        if (pageCount < FirstPage)
        {
            return false;
        }

        switch (choice)
        {
            case ExtractPagesChoice.CurrentPage:
                if (currentPage < FirstPage || currentPage > pageCount)
                {
                    return false;
                }

                pages = [currentPage];
                return true;
            case ExtractPagesChoice.SelectedThumbnails:
                return TrySelected(selectedPages, pageCount, out pages);
            case ExtractPagesChoice.PageRange:
                return TryParse(rangeText, pageCount, out pages);
            default:
                return false;
        }
    }

    internal static bool CanAccept(
        ExtractPagesChoice choice,
        int pageCount,
        int currentPage,
        IReadOnlyList<int> selectedPages,
        string rangeText,
        string name)
    {
        return !string.IsNullOrWhiteSpace(name)
            && TryResolve(choice, pageCount, currentPage, selectedPages, rangeText, out _);
    }

    private static bool TrySelected(IReadOnlyList<int> selectedPages, int pageCount, out int[] pages)
    {
        pages = [];
        if (selectedPages.Count == 0)
        {
            return false;
        }

        foreach (var page in selectedPages)
        {
            if (page < FirstPage || page > pageCount)
            {
                return false;
            }
        }

        pages = DocumentOrder(selectedPages);
        return pages.Length > 0;
    }

    private static bool TryPage(string text, int pageCount, out int page)
    {
        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out page)
            && page >= FirstPage
            && page <= pageCount;
    }

    private static int[] CopyPages(IReadOnlyList<int> selectedPages)
    {
        var pages = new int[selectedPages.Count];
        for (var index = 0; index < selectedPages.Count; index++)
        {
            pages[index] = selectedPages[index];
        }

        return pages;
    }

    private TextBox Field()
    {
        var box = new TextBox();
        box.SetResourceReference(WidthProperty, "App.FieldWidth");
        return box;
    }

    private static TextBlock Label(string text)
    {
        return new TextBlock { Text = text };
    }

    private void ApplyChoice(ExtractPagesChoice choice)
    {
        _current.IsChecked = choice == ExtractPagesChoice.CurrentPage;
        _selected.IsChecked = choice == ExtractPagesChoice.SelectedThumbnails;
        _range.IsChecked = choice == ExtractPagesChoice.PageRange;
        ApplyRangeBox();
    }

    private void OnChoiceChanged(object sender, RoutedEventArgs e)
    {
        ApplyRangeBox();
        RefreshOk();
    }

    private void ApplyRangeBox()
    {
        var range = _range.IsChecked == true;
        _rangeText.IsEnabled = range;
        _rangeText.Visibility = range ? Visibility.Visible : Visibility.Collapsed;
    }

    private void HideIcon()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, ExtendedStyleIndex);
        SetWindowLong(hwnd, ExtendedStyleIndex, style | DialogModalFrame);
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, NoSize | NoMove | NoZOrder | FrameChanged);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshOk();
    }

    private void RefreshOk()
    {
        _ok.IsEnabled = CanAccept(Choice, _pageCount, _currentPage, _selectedPages, _rangeText.Text, _name.Text);
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (!CanAccept(Choice, _pageCount, _currentPage, _selectedPages, _rangeText.Text, _name.Text))
        {
            return;
        }

        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
