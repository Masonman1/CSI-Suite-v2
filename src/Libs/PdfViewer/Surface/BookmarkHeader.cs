using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace PdfViewer.Surface;

internal sealed class BookmarkHeader : DockPanel
{
    public const string PageName = "BookmarkPageNumber";
    public const string ColumnName = "BookmarkPageColumn";
    public const string TitleName = "BookmarkTitle";
    private const string NoPage = "—";

    private readonly TextBlock _title;
    private TextBox? _edit;

    private BookmarkHeader(string title, string pageText, bool missingPage, bool outOfOrder)
    {
        Title = title;
        LastChildFill = true;

        var column = new StackPanel
        {
            Name = ColumnName,
            Orientation = Orientation.Horizontal
        };
        column.SetBinding(
            VisibilityProperty,
            new Binding(nameof(SurfaceHostWindow.ShowBookmarkPages))
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(SurfaceHostWindow), 1),
                Converter = new BooleanToVisibilityConverter()
            });

        var page = new TextBlock
        {
            Name = PageName,
            Text = pageText,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        page.SetResourceReference(WidthProperty, "App.BookmarkPageWidth");
        page.SetResourceReference(TextBlock.FontFamilyProperty, "App.BookmarkPageFontFamily");
        page.Typography.NumeralAlignment = FontNumeralAlignment.Tabular;
        if (missingPage)
        {
            page.SetResourceReference(TextBlock.ForegroundProperty, "App.BookmarkNoPage");
        }
        else if (outOfOrder)
        {
            page.FontWeight = FontWeights.Bold;
            page.SetResourceReference(TextBlock.ForegroundProperty, "App.BookmarkOutOfOrder");
        }

        column.Children.Add(page);
        SetDock(column, Dock.Left);
        Children.Add(column);

        _title = new TextBlock
        {
            Name = TitleName,
            Text = title,
            VerticalAlignment = VerticalAlignment.Center
        };
        _title.SetResourceReference(MarginProperty, "App.BookmarkPageGap");
        Children.Add(_title);
    }

    public string Title { get; }

    public TextBox? Editor => _edit;

    public static BookmarkHeader Create(PdfBookmark bookmark, bool outOfOrder)
    {
        ArgumentNullException.ThrowIfNull(bookmark);
        var missing = bookmark.Page is null;
        var pageText = bookmark.Page is int page
            ? page.ToString(CultureInfo.InvariantCulture)
            : NoPage;
        return new BookmarkHeader(bookmark.Title, pageText, missing, outOfOrder && !missing);
    }

    public TextBox BeginEdit()
    {
        if (_edit is not null)
        {
            return _edit;
        }

        Children.Remove(_title);
        _edit = new TextBox
        {
            Text = Title,
            VerticalAlignment = VerticalAlignment.Center
        };
        _edit.SetResourceReference(MarginProperty, "App.BookmarkPageGap");
        Children.Add(_edit);
        return _edit;
    }

    public void EndEdit()
    {
        if (_edit is null)
        {
            return;
        }

        Children.Remove(_edit);
        _edit = null;
        if (!Children.Contains(_title))
        {
            Children.Add(_title);
        }
    }

    public override string ToString()
    {
        return Title;
    }
}
