using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Syncfusion.Windows.Tools.Controls;
using Common.Core;
using PdfLibrary.Builder;
using PdfViewer;
using PdfViewer.Surface;
using PdfViewer.Tests;
using Xunit;

namespace Playground.App.Tests;

public sealed class SurfaceHostTests
{
    [Fact]
    public void Surface_host_shows_color_and_thickness()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    Assert.Equal("Playground", window.Title);
                    Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.Equal("Rectangle", MarkupToolbarAssert.Label(window, "RectangleButton"));
                    Assert.Equal("Line", MarkupToolbarAssert.Label(window, "LineButton"));
                    Assert.Equal("Arrow", MarkupToolbarAssert.Label(window, "ArrowButton"));
                    Assert.Equal("Cloud", MarkupToolbarAssert.Label(window, "CloudButton"));
                    Assert.Equal("Highlight", MarkupToolbarAssert.Label(window, "HighlightButton"));
                    Assert.Equal("Strike-through", MarkupToolbarAssert.Label(window, "StrikeThroughButton"));
                    Assert.Equal("Text Box", MarkupToolbarAssert.Label(window, "TextButton"));
                    Assert.Equal("Typewriter", MarkupToolbarAssert.Label(window, "TypewriterButton"));
                    Assert.Equal("Callout", MarkupToolbarAssert.Label(window, "CalloutButton"));
                    Assert.Equal("Stamp", MarkupToolbarAssert.Label(window, "StampButton"));
                    Assert.Null(window.FindName("SelectButton"));
                    Assert.Null(window.FindName("HandButton"));
                    Assert.Null(window.FindName("ImportStampButton"));
                    var rectCloudBar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var color = Assert.IsType<Button>(rectCloudBar.FindName("ColorSwatch"));
                    var thickness = RectCloudThickness(window);
                    window.Show();
                    WaitForSelect(window);
                    Assert.Equal(Visibility.Collapsed, rectCloudBar.Visibility);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => thickness.Text == InvariantNumber.Text(3) && thickness.IsVisible);
                    Assert.Equal(Visibility.Visible, rectCloudBar.Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar")).Visibility);
                    var brush = Assert.IsType<SolidColorBrush>(color.Background);
                    Assert.Equal(Colors.Red, brush.Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_markup_toolbar_shows_the_locked_set()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    var size = Assert.IsType<double>(window.FindResource("App.IconSize"));
                    var fontSize = Assert.IsType<double>(window.FindResource("App.MarkupLabelFontSize"));
                    var margin = Assert.IsType<Thickness>(window.FindResource("App.ItemMargin"));
                    var separatorWidth = Assert.IsType<double>(window.FindResource("App.SeparatorWidth"));
                    Assert.True(window.UseLayoutRounding);
                    Assert.True(window.SnapsToDevicePixels);
                    var bar = Assert.IsType<StackPanel>(window.FindName("MarkupBar"));
                    Assert.Equal(Orientation.Horizontal, bar.Orientation);
                    Assert.Equal(16, bar.Children.Count);
                    Assert.Null(window.FindName("SelectButton"));
                    Assert.Null(window.FindName("HandButton"));
                    MarkupToolbarAssert.Tool(window, "TypewriterButton", "Typewriter", "typewriter.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "TextButton", "Text Box", "text-box.png", size, fontSize, margin);
                    Assert.Same(bar.Children[0], window.FindName("TypewriterButton"));
                    Assert.Same(bar.Children[1], window.FindName("TextButton"));
                    MarkupToolbarAssert.Tool(window, "LineButton", "Line", "line.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "ArrowButton", "Arrow", "arrow.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "RectangleButton", "Rectangle", "rectangle.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "CloudButton", "Cloud", "cloud.png", size, fontSize, margin);
                    Assert.Same(bar.Children[5], window.FindName("LineButton"));
                    Assert.Same(bar.Children[6], window.FindName("ArrowButton"));
                    Assert.Same(bar.Children[7], window.FindName("RectangleButton"));
                    Assert.Same(bar.Children[8], window.FindName("CloudButton"));
                    MarkupToolbarAssert.Tool(window, "HighlightButton", "Highlight", "highlight.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "StrikeThroughButton", "Strike-through", "strike-through.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "CalloutButton", "Callout", "callout.png", size, fontSize, margin);
                    MarkupToolbarAssert.Tool(window, "StampButton", "Stamp", "stamp.png", size, fontSize, margin);
                    Assert.Same(bar.Children[12], window.FindName("HighlightButton"));
                    Assert.Same(bar.Children[13], window.FindName("StrikeThroughButton"));
                    Assert.Same(bar.Children[14], window.FindName("CalloutButton"));
                    Assert.Same(bar.Children[15], window.FindName("StampButton"));
                    Assert.Equal(10d, fontSize);
                    window.Show();
                    var typewriter = Assert.IsType<Button>(window.FindName("TypewriterButton"));
                    ViewerTestHost.Until(() => typewriter.ActualHeight > 0);
                    MarkupToolbarAssert.Seamless(typewriter);
                    MarkupToolbarAssert.Seamless(Assert.IsType<Button>(window.FindName("TextButton")));
                    MarkupToolbarAssert.Seamless(Assert.IsType<Button>(window.FindName("LineButton")));
                    MarkupToolbarAssert.Seamless(Assert.IsType<Button>(window.FindName("StampButton")));
                    MarkupToolbarAssert.GroupSeparator(bar, 2, separatorWidth, typewriter.ActualHeight);
                    MarkupToolbarAssert.GroupSeparator(bar, 9, separatorWidth, typewriter.ActualHeight);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Property_bar_button_spacing_matches_the_other_toolbars()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    window.UpdateLayout();
                    var padding = Assert.IsType<Thickness>(window.FindResource("App.BarPadding"));
                    var markupButton = Assert.IsType<Button>(window.FindName("TypewriterButton"));
                    var markupBar = Assert.IsType<Border>(Assert.IsType<StackPanel>(window.FindName("MarkupBar")).Parent);
                    var propertiesBar = Assert.IsType<Border>(window.FindName("PropertiesBar"));
                    var navigationBar = Assert.IsType<Border>(window.FindName("NavigationBar"));
                    Assert.Equal(padding, markupBar.Padding);
                    Assert.Equal(padding, propertiesBar.Padding);
                    Assert.Equal(padding, navigationBar.Padding);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    AssertBarButtonSpacing(
                        propertiesBar,
                        Assert.IsType<Button>(typewriterBar.FindName("BoldButton")),
                        markupBar,
                        markupButton);
                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    AssertBarButtonBottomSpacing(
                        propertiesBar,
                        Assert.IsType<Button>(textBoxBar.FindName("BoldButton")),
                        markupBar,
                        markupButton);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_text_tool_shows_font_size_and_color()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var fontSize = TextBoxFontSize(textBoxBar);
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12));
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    var swatch = Assert.IsType<SolidColorBrush>(Assert.IsType<Button>(textBoxBar.FindName("TextColorSwatch")).Background);
                    Assert.Equal(Colors.Black, swatch.Color);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var typewriterReady = false;
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    var typewriterSize = TypewriterFontSize(typewriterBar);
                    ViewerTestHost.Until(() =>
                    {
                        if (textBoxBar.Visibility == Visibility.Collapsed)
                        {
                            typewriterReady = true;
                        }

                        return typewriterReady
                            && typewriterBar.Visibility == Visibility.Visible
                            && typewriterSize.Text == InvariantNumber.Text(12);
                    });
                    Assert.Equal(Visibility.Visible, typewriterBar.Visibility);
                    Assert.Equal(Visibility.Collapsed, textBoxBar.Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    var calloutBar = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutBar.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.Equal(Visibility.Collapsed, typewriterBar.Visibility);
                    Assert.Equal(InvariantNumber.Text(0), Assert.IsType<TextBox>(calloutBar.FindName("FillOpacityBox")).Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Text_box_opens_an_in_place_editor_and_commits_on_escape()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var fontSize = TextBoxFontSize(textBoxBar);

                    var textButton = Assert.IsType<Button>(window.FindName("TextButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12)
                        && ReferenceEquals(textButton.Background, activeTool));
                    fontSize.Text = InvariantNumber.Text(18);
                    fontSize.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    fontSize.Text = string.Empty;
                    ViewerTestHost.Until(() => fontSize.Text == InvariantNumber.Text(18)
                        && SavedThickness(settings, "Surface.TextBox.FontSize", InvariantNumber.Text(18)), 10000);

                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Release(ViewPoint(view, new Point(40, 50)));
                    Assert.Empty(session.Markup.Items);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Equal(Visibility.Visible, textBoxBar.Visibility);

                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(120, 110)));
                    view.Release(ViewPoint(view, new Point(220, 160)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    var box = Assert.IsType<TextBoxMarkup>(Assert.Single(session.Markup.Items));
                    AssertRect(new Rect(new Point(40, 50), new Point(220, 160)), box.Bounds);
                    Assert.Equal(18, box.FontSize);
                    Assert.Same(box, session.Pages[1].Selected);
                    var editor = FindTypewriterEditor(window);
                    Assert.True(editor.IsVisible);
                    Assert.NotNull(editor.CaretBrush);
                    Assert.Equal(TextWrapping.Wrap, editor.TextWrapping);
                    Assert.Equal(Brushes.Transparent, editor.Background);
                    ViewerTestHost.Until(() => editor.IsKeyboardFocused);
                    editor.Text = "Hi";
                    Assert.Equal("Hi", editor.Text);
                    RaiseKey(editor, Key.Enter);
                    Assert.Contains("\n", editor.Text.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
                    Assert.True(session.Pages[1].IsEditing);
                    editor.Text = "Hello";
                    RaiseKey(editor, Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Equal("Hello", box.Text);
                    Assert.Same(box, session.Pages[1].Selected);
                    Assert.Equal(Visibility.Visible, textBoxBar.Visibility);

                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && ReferenceEquals(textButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(90, 240)));
                    view.Release(ViewPoint(view, new Point(180, 280)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Gone";
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Equal(2, session.Markup.Items.Count);
                    var kept = Assert.IsType<TextBoxMarkup>(session.Markup.Items[1]);
                    Assert.Equal("Gone", kept.Text);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Text_box_exit_and_empty_commit_use_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var fontSize = TextBoxFontSize(textBoxBar);

                    var textButton = Assert.IsType<Button>(window.FindName("TextButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12)
                        && ReferenceEquals(textButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(120, 110)));
                    view.Release(ViewPoint(view, new Point(220, 160)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Keep";
                    view.Press(ViewPoint(view, new Point(300, 300)), 1);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    var kept = Assert.IsType<TextBoxMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Equal("Keep", kept.Text);
                    Assert.Same(kept, session.Pages[1].Selected);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    Assert.Null(session.Pages[1].Selected);

                    view.Press(ViewPoint(view, new Point(80, 90)), 1);
                    view.Release(ViewPoint(view, new Point(80, 90)));
                    Assert.Same(kept, session.Pages[1].Selected);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);

                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && ReferenceEquals(textButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(90, 240)));
                    view.Release(ViewPoint(view, new Point(180, 280)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = string.Empty;
                    RaiseKey(FindTypewriterEditor(window), Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Single(session.Markup.Items);
                    Assert.Same(kept, session.Markup.Items[0]);

                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && ReferenceEquals(textButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(90, 240)));
                    view.Release(ViewPoint(view, new Point(180, 280)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "   ";
                    RaiseKey(FindTypewriterEditor(window), Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Single(session.Markup.Items);
                    Assert.Same(kept, session.Markup.Items[0]);
                    Assert.Null(session.Pages[1].Selected);

                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && ReferenceEquals(textButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(90, 240)));
                    view.Release(ViewPoint(view, new Point(180, 280)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Page";
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.False(session.Page(1).IsEditing);
                    var paged = Assert.IsType<TextBoxMarkup>(session.Page(1).Layer.Items[1]);
                    Assert.Equal("Page", paged.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Callout_opens_an_in_place_editor_and_commits_on_escape()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var calloutProperties = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    var fontSize = Assert.IsType<TextBox>(calloutProperties.FindName("FontSizeBox"));

                    var calloutButton = Assert.IsType<Button>(window.FindName("CalloutButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12)
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    fontSize.Text = InvariantNumber.Text(18);
                    fontSize.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    fontSize.Text = string.Empty;
                    ViewerTestHost.Until(() => fontSize.Text == InvariantNumber.Text(18)
                        && SavedThickness(settings, "Surface.Callout.FontSize", InvariantNumber.Text(18)), 10000);

                    var tip = new Point(40, 200);
                    var origin = new Point(180, 60);
                    view.Press(ViewPoint(view, tip), 1);
                    view.Release(ViewPoint(view, tip));
                    Assert.Empty(session.Markup.Items);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Equal(Visibility.Visible, calloutProperties.Visibility);
                    view.Move(ViewPoint(view, origin));
                    view.Press(ViewPoint(view, origin), 1);
                    view.Move(ViewPoint(view, new Point(origin.X + 80, origin.Y + 70)));
                    view.Release(ViewPoint(view, new Point(origin.X + 80, origin.Y + 70)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(Assert.Single(session.Markup.Items));
                    AssertPoint(tip, callout.LeaderTip(0));
                    AssertPoint(origin, callout.Box.TopLeft);
                    Assert.Equal(18, callout.FontSize);
                    Assert.Same(callout, session.Pages[1].Selected);
                    var editor = FindTypewriterEditor(window);
                    Assert.True(editor.IsVisible);
                    Assert.NotNull(editor.CaretBrush);
                    Assert.Equal(TextWrapping.Wrap, editor.TextWrapping);
                    Assert.Equal(Brushes.Transparent, editor.Background);
                    ViewerTestHost.Until(() => editor.IsKeyboardFocused);
                    editor.Text = "Hi";
                    Assert.Equal("Hi", editor.Text);
                    RaiseKey(editor, Key.Enter);
                    Assert.Contains("\n", editor.Text.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
                    Assert.True(session.Pages[1].IsEditing);
                    editor.Text = "Hello";
                    RaiseKey(editor, Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Equal("Hello", callout.Text);
                    Assert.Same(callout, session.Pages[1].Selected);
                    Assert.Equal(Visibility.Visible, calloutProperties.Visibility);

                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Release(ViewPoint(view, new Point(40, 320)));
                    view.Press(ViewPoint(view, new Point(180, 240)), 1);
                    view.Release(ViewPoint(view, new Point(180, 240)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Gone";
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Equal(2, session.Markup.Items.Count);
                    var kept = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(session.Markup.Items[1]);
                    Assert.Equal("Gone", kept.Text);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Callout_exit_and_empty_commit_use_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var calloutProperties = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    var fontSize = Assert.IsType<TextBox>(calloutProperties.FindName("FontSizeBox"));

                    var calloutButton = Assert.IsType<Button>(window.FindName("CalloutButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12)
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(180, 60)), 1);
                    view.Release(ViewPoint(view, new Point(180, 60)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Keep";
                    view.Press(ViewPoint(view, new Point(300, 300)), 1);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    var kept = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Equal("Keep", kept.Text);
                    Assert.Same(kept, session.Pages[1].Selected);

                    var beforeTip = kept.LeaderTip(0);
                    var beforeBox = kept.Box;
                    var center = new Point(beforeBox.Left + (beforeBox.Width / 2), beforeBox.Top + (beforeBox.Height / 2));
                    view.Press(ViewPoint(view, center), 1);
                    view.Move(ViewPoint(view, center + new Vector(24, 10)));
                    view.Release(ViewPoint(view, center + new Vector(24, 10)));
                    AssertPoint(beforeTip, kept.LeaderTip(0));
                    AssertRect(Rect.Offset(beforeBox, new Vector(24, 10)), kept.Box);

                    var tip = kept.LeaderTip(0);
                    var movedTip = new Point(tip.X + 12, tip.Y + 8);
                    view.Press(ViewPoint(view, tip), 1);
                    view.Move(ViewPoint(view, movedTip));
                    view.Release(ViewPoint(view, movedTip));
                    AssertPoint(movedTip, kept.LeaderTip(0));
                    AssertRect(Rect.Offset(beforeBox, new Vector(24, 10)), kept.Box);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    Assert.Null(session.Pages[1].Selected);

                    view.Press(ViewPoint(view, kept.Box.TopLeft + new Vector(20, 16)), 1);
                    view.Release(ViewPoint(view, kept.Box.TopLeft + new Vector(20, 16)));
                    Assert.Same(kept, session.Pages[1].Selected);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);

                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Release(ViewPoint(view, new Point(40, 320)));
                    view.Press(ViewPoint(view, new Point(180, 240)), 1);
                    view.Release(ViewPoint(view, new Point(180, 240)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = string.Empty;
                    RaiseKey(FindTypewriterEditor(window), Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Single(session.Markup.Items);
                    Assert.Same(kept, session.Markup.Items[0]);

                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Release(ViewPoint(view, new Point(40, 320)));
                    view.Press(ViewPoint(view, new Point(180, 240)), 1);
                    view.Release(ViewPoint(view, new Point(180, 240)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "   ";
                    RaiseKey(FindTypewriterEditor(window), Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Single(session.Markup.Items);
                    Assert.Same(kept, session.Markup.Items[0]);
                    Assert.Null(session.Pages[1].Selected);

                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Release(ViewPoint(view, new Point(40, 320)));
                    view.Press(ViewPoint(view, new Point(180, 240)), 1);
                    view.Release(ViewPoint(view, new Point(180, 240)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Page";
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.False(session.Page(1).IsEditing);
                    var paged = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(session.Page(1).Layer.Items[1]);
                    Assert.Equal("Page", paged.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Typewriter_opens_an_in_place_editor_and_commits_on_escape()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    var fontSize = TypewriterFontSize(typewriterBar);

                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12));
                    fontSize.Text = InvariantNumber.Text(18);
                    fontSize.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    fontSize.Text = string.Empty;
                    ViewerTestHost.Until(() => fontSize.Text == InvariantNumber.Text(18)
                        && SavedThickness(settings, "Surface.Typewriter.FontSize", InvariantNumber.Text(18)), 10000);

                    view.Press(ViewPoint(view, new Point(90, 140)), 1);
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    var editor = FindTypewriterEditor(window);
                    Assert.True(editor.IsVisible);
                    Assert.NotNull(editor.CaretBrush);
                    ViewerTestHost.Until(() => editor.IsKeyboardFocused);
                    window.UpdateLayout();
                    Assert.True(editor.ActualHeight >= editor.FontSize);
                    Assert.True(editor.ActualWidth >= editor.FontSize * 4);
                    var emptyWidth = editor.ActualWidth;
                    var emptyHeight = editor.ActualHeight;
                    editor.Text = "Hi";
                    Assert.Equal("Hi", editor.Text);
                    window.UpdateLayout();
                    Assert.True(editor.ActualHeight >= editor.FontSize);
                    Assert.True(editor.ActualWidth >= emptyWidth);
                    RaiseKey(editor, Key.Enter);
                    Assert.Contains("\n", editor.Text.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
                    Assert.True(session.Pages[1].IsEditing);
                    editor.Text = "Hello";
                    window.UpdateLayout();
                    Assert.True(editor.ActualHeight >= emptyHeight);
                    Assert.True(editor.ActualWidth >= editor.FontSize * 4);

                    view.Press(ViewPoint(view, new Point(180, 160)), 1);
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing && session.Markup.Items.Count == 1);
                    var first = Assert.IsType<TypewriterMarkup>(session.Markup.Items[0]);
                    Assert.Equal("Hello", first.Text);
                    Assert.Equal(18, first.FontSize);
                    AssertPoint(new Point(90, 140), first.Insertion);
                    var next = FindTypewriterEditor(window);
                    next.Text = "There";
                    ViewerTestHost.Until(() => next.IsKeyboardFocused);
                    RaiseKey(next, Key.Escape);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.Equal(2, session.Markup.Items.Count);
                    var second = Assert.IsType<TypewriterMarkup>(session.Markup.Items[1]);
                    Assert.Equal("There", second.Text);
                    Assert.Same(second, session.Pages[1].Selected);
                    Assert.Equal(Visibility.Visible, typewriterBar.Visibility);
                    fontSize.Text = InvariantNumber.Text(20);
                    fontSize.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => second.FontSize == 20);
                    Assert.Equal(18, first.FontSize);

                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Gone";
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Equal(3, session.Markup.Items.Count);
                    var kept = Assert.IsType<TypewriterMarkup>(session.Markup.Items[2]);
                    Assert.Equal("Gone", kept.Text);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Typewriter_exit_and_other_pane_commit_the_open_draft()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    var fontSize = TypewriterFontSize(typewriterBar);

                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12));
                    view.Press(ViewPoint(view, new Point(90, 140)), 1);
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Keep";
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.False(session.Page(1).IsEditing);
                    var kept = Assert.IsType<TypewriterMarkup>(Assert.Single(session.Page(1).Layer.Items));
                    Assert.Equal("Keep", kept.Text);
                    Assert.Null(session.Page(1).Selected);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "   ";
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Single(session.Pages[1].Layer.Items);
                    Assert.Null(FindAcceptsReturn(window));

                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    Assert.Equal(3, grid.Children.Count);
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && second.RenderSize.Width > 0);
                    Activate(view);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(50, 220)), 1);
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Split";
                    Activate(second);
                    second.Press(ViewPoint(second, new Point(40, 40)), 1);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    Assert.False(session.Pages[1].IsEditing);
                    Assert.Equal(2, session.Pages[1].Layer.Items.Count);
                    var split = Assert.IsType<TypewriterMarkup>(session.Pages[1].Layer.Items[1]);
                    Assert.Equal("Split", split.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_hides_the_property_surface_for_the_stamp_tool()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var text = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var callout = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    HostStampLibrary.Open(path).Add("Mark", HostStampPng());
                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed
                        && text.Visibility == Visibility.Collapsed
                        && callout.Visibility == Visibility.Collapsed
                        && highlight.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, text.Visibility);
                    Assert.Equal(Visibility.Collapsed, callout.Visibility);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StrikePropertyBar>(window.FindName("StrikePropertyBar")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar")).Visibility);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_stamp_preview_places_resizes_rotates_and_exits()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stampButton = Assert.IsType<Button>(window.FindName("StampButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    var idleTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground"));

                    stampButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var empty = Assert.IsType<ContextMenu>(stampButton.ContextMenu);
                    Assert.True(empty.IsOpen);
                    Assert.Equal(StampPicker.ImportHeader, Assert.IsType<MenuItem>(Assert.Single(empty.Items)).Header);
                    empty.IsOpen = false;
                    Assert.False(ReferenceEquals(stampButton.Background, activeTool));
                    Assert.Empty(session.Pages[1].Layer.Items);

                    HostStampLibrary.Open(settings).Add("Mark", HostStampPng());
                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    view.Move(ViewPoint(view, new Point(120, 110)));
                    Assert.NotEmpty(session.Pages[1].Overlay.Children);
                    Assert.Empty(session.Pages[1].Layer.Items);
                    view.Press(ViewPoint(view, new Point(120, 110)), 1);
                    view.Release(ViewPoint(view, new Point(120, 110)));
                    var stamp = Assert.IsType<PdfViewer.Surface.StampMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Same(stamp, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, idleTool));
                    Assert.Same(stamp, session.Pages[1].Selected);

                    var outer = new Point(stamp.Bounds.Left - 2, stamp.Bounds.Top - 2);
                    Assert.True(stamp.HitsHandle(outer));
                    Assert.Same(stamp, session.Pages[1].Layer.HitTest(outer));
                    var opposite = stamp.Bounds.BottomRight;
                    var resized = new Point(stamp.Bounds.Left + 10, stamp.Bounds.Top + 8);
                    view.Press(ViewPoint(view, stamp.Bounds.TopLeft), 1);
                    view.Move(ViewPoint(view, resized));
                    view.Release(ViewPoint(view, resized));
                    Assert.Equal(resized.X, stamp.Bounds.Left, 3);
                    Assert.Equal(resized.Y, stamp.Bounds.Top, 3);
                    Assert.Equal(opposite.X, stamp.Bounds.Right, 3);
                    Assert.Equal(opposite.Y, stamp.Bounds.Bottom, 3);
                    Assert.Same(stamp, session.Pages[1].Selected);

                    var center = SurfaceRotation.Center(stamp.Bounds);
                    var rest = SurfaceHandle.RotateCenter(stamp.Bounds);
                    Assert.True(stamp.HitsHandle(rest));
                    Assert.Same(stamp, session.Pages[1].Layer.HitTest(rest));
                    var turned = new Point(center.X + (center.Y - rest.Y), center.Y);
                    view.Press(ViewPoint(view, rest), 1);
                    view.Move(ViewPoint(view, turned));
                    view.Release(ViewPoint(view, turned));
                    Assert.Equal(90, stamp.Angle, 3);
                    Assert.Same(stamp, session.Pages[1].Selected);

                    var body = SurfaceRotation.Center(stamp.Bounds);
                    var moved = body + new Vector(16, 12);
                    var before = stamp.Bounds;
                    view.Press(ViewPoint(view, body), 1);
                    view.Move(ViewPoint(view, moved));
                    view.Release(ViewPoint(view, moved));
                    Assert.Equal(before.X + 16, stamp.Bounds.X, 3);
                    Assert.Equal(before.Y + 12, stamp.Bounds.Y, 3);
                    Assert.Equal(before.Width, stamp.Bounds.Width, 3);
                    Assert.Equal(before.Height, stamp.Bounds.Height, 3);
                    Assert.Equal(90, stamp.Angle, 3);

                    RaiseEscape(window);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    Assert.Single(session.Pages[1].Layer.Items);

                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(220, 180)), 1);
                    view.Release(ViewPoint(view, new Point(220, 180)));
                    var second = Assert.IsType<PdfViewer.Surface.StampMarkup>(session.Pages[1].Layer.Items[1]);
                    Assert.Same(second, session.Pages[1].Selected);
                    view.Press(ViewPoint(view, new Point(8, 8)), 1);
                    view.Release(ViewPoint(view, new Point(8, 8)));
                    Assert.Null(session.Pages[1].Selected);

                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(300, 220)), 1);
                    view.Release(ViewPoint(view, new Point(300, 220)));
                    Assert.Equal(3, session.Pages[1].Layer.Items.Count);
                    Assert.NotNull(session.Pages[1].Selected);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);

                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(360, 260)), 1);
                    view.Release(ViewPoint(view, new Point(360, 260)));
                    Assert.NotNull(session.Pages[1].Selected);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Pages[2].Selected);
                    Assert.Equal(4, session.Page(1).Layer.Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_stamp_picker_lists_saved_stamps_and_imports()
    {
        var settings = TempFiles.NewPath();
        var importPath = Path.Combine(Path.GetTempPath(), "Mark-" + Guid.NewGuid().ToString("N") + ".png");
        try
        {
            File.WriteAllBytes(importPath, HostStampPng());
            ViewerTestHost.Run(() =>
            {
                var first = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    first.Show();
                    WaitForSelect(first);
                    var stampButton = Assert.IsType<Button>(first.FindName("StampButton"));
                    stampButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var empty = Assert.IsType<ContextMenu>(stampButton.ContextMenu);
                    Assert.True(empty.IsOpen);
                    Assert.Equal(StampPicker.ImportHeader, Assert.IsType<MenuItem>(Assert.Single(empty.Items)).Header);
                    empty.IsOpen = false;

                    var importing = first.ImportStampFileAsync(importPath);
                    ViewerTestHost.Until(() => importing.IsCompleted);
                    importing.GetAwaiter().GetResult();
                    var activeTool = Assert.IsType<SolidColorBrush>(first.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    var listed = Assert.Single(HostStampLibrary.Open(settings).Load());
                    Assert.Equal(Path.GetFileNameWithoutExtension(importPath), listed.Name);
                }
                finally
                {
                    first.Close();
                    ViewerTestHost.Await(first.PlacementSaved);
                }

                var second = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    second.Show();
                    WaitForSelect(second);
                    var stampButton = Assert.IsType<Button>(second.FindName("StampButton"));
                    stampButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var menu = Assert.IsType<ContextMenu>(stampButton.ContextMenu);
                    Assert.True(menu.IsOpen);
                    Assert.Equal(2, menu.Items.Count);
                    Assert.StartsWith("Mark-", Assert.IsType<MenuItem>(menu.Items[0]).Header?.ToString(), StringComparison.Ordinal);
                    Assert.Equal(StampPicker.ImportHeader, Assert.IsType<MenuItem>(menu.Items[1]).Header);
                    ChooseStamp(second, Assert.IsType<MenuItem>(menu.Items[0]).Header!.ToString()!);
                    var activeTool = Assert.IsType<SolidColorBrush>(second.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(second.FindName("Fault")).Text);
                }
                finally
                {
                    second.Close();
                    ViewerTestHost.Await(second.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(importPath))
            {
                File.Delete(importPath);
            }
        }
    }

    [Fact]
    public void Surface_host_stamp_import_parses_off_the_ui_thread()
    {
        var settings = TempFiles.NewPath();
        var importPath = Path.Combine(Path.GetTempPath(), "Mark-" + Guid.NewGuid().ToString("N") + ".png");
        try
        {
            File.WriteAllBytes(importPath, HeavyStampPng());
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var before = StampAppearanceTemps();
                    var importing = window.ImportStampFileAsync(importPath);
                    Assert.False(importing.IsCompleted);
                    var sawParseOffUi = false;
                    var probed = false;
                    window.Dispatcher.BeginInvoke(() => probed = true);
                    ViewerTestHost.Until(() =>
                    {
                        if (!importing.IsCompleted && StampAppearanceTemps() > before)
                        {
                            sawParseOffUi = true;
                        }

                        return importing.IsCompleted && probed;
                    }, 10000);
                    importing.GetAwaiter().GetResult();
                    Assert.True(sawParseOffUi);
                    Assert.True(probed);
                    var stampButton = Assert.IsType<Button>(window.FindName("StampButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(importPath))
            {
                File.Delete(importPath);
            }
        }
    }

    [Fact]
    public void Surface_host_stamp_choose_failure_is_reported()
    {
        var settings = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    HostStampLibrary.Open(settings).Add("Mark", HostStampPng());
                    var folder = StampLibraryPath.In(Path.GetDirectoryName(settings)!);
                    var empty = PdfDocumentBuilder.Create().ToByteArray();
                    foreach (var pdf in Directory.GetFiles(folder, "*.pdf"))
                    {
                        File.WriteAllBytes(pdf, empty);
                    }

                    ChooseStamp(window, "Mark");
                    var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
                    ViewerTestHost.Until(() => fault.Text.Length > 0, 10000);
                    Assert.Equal("Stamp PDF has no page.", fault.Text);
                    var stampButton = Assert.IsType<Button>(window.FindName("StampButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    Assert.False(ReferenceEquals(stampButton.Background, activeTool));
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
        }
    }

    [Fact]
    public void Surface_host_stamp_load_is_discarded_after_window_close()
    {
        var settings = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    HostStampLibrary.Open(settings).Add("Mark", HeavyStampPng());
                    var before = StampAppearanceTemps();
                    StartChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => StampAppearanceTemps() > before, 10000);
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                    ViewerTestHost.Until(() => StampAppearanceTemps() == before, 10000);
                    var probed = false;
                    window.Dispatcher.BeginInvoke(() => probed = true);
                    ViewerTestHost.Until(() => probed);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
        }
    }

    [Fact]
    public void Surface_host_stamp_load_is_discarded_after_tool_switch()
    {
        var settings = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    HostStampLibrary.Open(settings).Add("Mark", HeavyStampPng());
                    var before = StampAppearanceTemps();
                    StartChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => StampAppearanceTemps() > before, 10000);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var rectangle = Assert.IsType<Button>(window.FindName("RectangleButton"));
                    var stampButton = Assert.IsType<Button>(window.FindName("StampButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangle.Background, activeTool));
                    ViewerTestHost.Until(() => StampAppearanceTemps() == before, 10000);
                    var probed = false;
                    window.Dispatcher.BeginInvoke(() => probed = true);
                    ViewerTestHost.Until(() => probed);
                    Assert.True(ReferenceEquals(rectangle.Background, activeTool));
                    Assert.False(ReferenceEquals(stampButton.Background, activeTool));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
        }
    }

    [Fact]
    public void Surface_host_stamp_load_is_discarded_after_tab_switch()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .Save(first);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .Save(second);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(first);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    var again = window.OpenDocumentAsync(second);
                    ViewerTestHost.Until(() => again.IsCompleted, 10000);
                    again.GetAwaiter().GetResult();
                    var secondSession = Assert.IsType<DocumentSession>(window.Session);
                    Assert.NotSame(firstSession, secondSession);
                    HostStampLibrary.Open(settings).Add("Mark", HeavyStampPng());
                    var before = StampAppearanceTemps();
                    StartChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => StampAppearanceTemps() > before, 10000);
                    var tabs = Assert.Single(Assert.IsType<Grid>(window.FindName("PrimaryPane")).Children.OfType<TabControl>());
                    Assert.IsType<TabItem>(tabs.Items[0]).IsSelected = true;
                    ViewerTestHost.Until(() => ReferenceEquals(window.Session, firstSession));
                    ViewerTestHost.Until(() => StampAppearanceTemps() == before, 10000);
                    var probed = false;
                    window.Dispatcher.BeginInvoke(() => probed = true);
                    ViewerTestHost.Until(() => probed);
                    var stampButton = Assert.IsType<Button>(window.FindName("StampButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    Assert.Same(firstSession, window.Session);
                    Assert.False(ReferenceEquals(stampButton.Background, activeTool));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(first))
            {
                File.Delete(first);
            }

            if (File.Exists(second))
            {
                File.Delete(second);
            }
        }
    }

    [Fact]
    public void Surface_host_latest_stamp_pick_wins_when_loads_overlap()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    HostStampLibrary.Open(settings).Add("Alpha", HeavyStampPng());
                    HostStampLibrary.Open(settings).Add("Beta", HostStampPng());
                    var entries = HostStampLibrary.Open(settings).Load();
                    var alpha = Assert.Single(entries, entry => entry.Name == "Alpha");
                    var beta = Assert.Single(entries, entry => entry.Name == "Beta");
                    var before = StampAppearanceTemps();
                    StartChooseStamp(window, "Alpha");
                    ViewerTestHost.Until(() => StampAppearanceTemps() > before, 10000);
                    StartChooseStamp(window, "Beta");
                    var stampButton = Assert.IsType<Button>(window.FindName("StampButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    ViewerTestHost.Until(() => ReferenceEquals(stampButton.Background, activeTool) && StampAppearanceTemps() == before, 10000);
                    var probed = false;
                    window.Dispatcher.BeginInvoke(() => probed = true);
                    ViewerTestHost.Until(() => probed);
                    Assert.True(ReferenceEquals(stampButton.Background, activeTool));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    view.Press(ViewPoint(view, new Point(120, 110)), 1);
                    view.Release(ViewPoint(view, new Point(120, 110)));
                    var stamp = Assert.IsType<PdfViewer.Surface.StampMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Equal(beta.Pdf, stamp.Pdf);
                    Assert.NotEqual(alpha.Pdf, stamp.Pdf);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_highlight_tool_shows_color_and_opacity()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var text = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var callout = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => highlight.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, text.Visibility);
                    Assert.Equal(Visibility.Collapsed, callout.Visibility);
                    var swatch = Assert.IsType<SolidColorBrush>(Assert.IsType<Button>(highlight.FindName("ColorSwatch")).Background);
                    Assert.Equal(Colors.Yellow, swatch.Color);
                    var opacityBox = Assert.IsType<TextBox>(highlight.FindName("OpacityBox"));
                    Assert.False(opacityBox.IsReadOnly);
                    Assert.Equal(InvariantNumber.Text(SurfaceHighlightDefaults.Percent(SurfaceHighlightDefaults.FallbackOpacity)), opacityBox.Text);
                    AssertFillPercent(highlight, "OpacityBox");
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Selected_highlight_opacity_commits_as_percent_and_keeps_the_saved_fraction()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);

                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var highlightBar = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    ViewerTestHost.Until(() => highlightBar.Visibility == Visibility.Visible && session.FragmentReads > 0);
                    var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                    var hello = Assert.Single(fragments);
                    var start = ViewPoint(view, new Point(hello.Bounds.Left, Center(hello.Bounds).Y));
                    var end = ViewPoint(view, new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                    ArmHighlight(view, session.Pages[1], start);
                    view.Move(end);
                    view.Release(end);
                    var markup = Assert.IsType<HighlightMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Equal(SurfaceHighlightDefaults.FallbackOpacity, markup.Opacity);

                    Assert.IsType<Button>(window.FindName("NavSelectButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => highlightBar.Visibility == Visibility.Collapsed);
                    var band = Assert.Single(markup.Bands);
                    var select = ViewPoint(view, Center(band));
                    view.Press(select, 1);
                    view.Release(select);
                    Assert.Same(markup, session.Pages[1].Selected);
                    ViewerTestHost.Until(() => highlightBar.Visibility == Visibility.Visible);
                    var opacityBox = Assert.IsType<TextBox>(highlightBar.FindName("OpacityBox"));
                    Assert.Equal(InvariantNumber.Text(SurfaceHighlightDefaults.Percent(SurfaceHighlightDefaults.FallbackOpacity)), opacityBox.Text);
                    AssertFillPercent(highlightBar, "OpacityBox");
                    opacityBox.Text = InvariantNumber.Text(80);
                    opacityBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => markup.Opacity == 0.8);
                    Assert.Equal(0.8, markup.Opacity);
                    Assert.Equal(InvariantNumber.Text(80), opacityBox.Text);
                    if (File.Exists(settings))
                    {
                        Assert.DoesNotContain("\"Surface.Highlight.Opacity\":\"0.8\"", File.ReadAllText(settings), StringComparison.Ordinal);
                    }

                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_property_bar_binds_the_locked_markup_defaults()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var bar = Assert.IsType<Border>(window.FindName("PropertiesBar"));
                    window.UpdateLayout();
                    var height = bar.ActualHeight;
                    var rectCloudBar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible);
                    var fillOpacity = Assert.IsType<TextBox>(rectCloudBar.FindName("FillOpacityBox"));
                    var scallopGroup = Assert.IsType<StackPanel>(rectCloudBar.FindName("ScallopGroup"));
                    Assert.Equal(Visibility.Visible, rectCloudBar.Visibility);
                    Assert.Equal(Visibility.Collapsed, scallopGroup.Visibility);
                    Assert.Equal(InvariantNumber.Text(SurfaceStroke.FallbackFillOpacity), fillOpacity.Text);

                    fillOpacity.Text = InvariantNumber.Text(40);
                    fillOpacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Rectangle.FillOpacity", InvariantNumber.Text(40)), 10000);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var shapeBar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => shapeBar.Visibility == Visibility.Visible
                        && rectCloudBar.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("ArrowButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var arrowSizeGroup = Assert.IsType<StackPanel>(shapeBar.FindName("ArrowSizeGroup"));
                    var arrowSizeBox = Assert.IsType<TextBox>(shapeBar.FindName("ArrowSizeBox"));
                    ViewerTestHost.Until(() => shapeBar.Visibility == Visibility.Visible
                        && rectCloudBar.Visibility == Visibility.Collapsed
                        && arrowSizeGroup.Visibility == Visibility.Visible
                        && arrowSizeBox.Text == InvariantNumber.Text(SurfaceStroke.FallbackArrowSize));
                    arrowSizeBox.Text = InvariantNumber.Text(16);
                    arrowSizeBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Arrow.ArrowSize", InvariantNumber.Text(16)), 10000);

                    Assert.IsType<Button>(window.FindName("CloudButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var scallopBox = Assert.IsType<TextBox>(rectCloudBar.FindName("ScallopBox"));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible
                        && scallopGroup.Visibility == Visibility.Visible
                        && scallopBox.Text == InvariantNumber.Text(SurfaceStroke.FallbackScallop));
                    scallopBox.Text = InvariantNumber.Text(24);
                    scallopBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Cloud.ScallopSize", InvariantNumber.Text(24)), 10000);
                    Assert.IsType<Button>(rectCloudBar.FindName("InvertButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Cloud.Invert", true.ToString()), 10000);

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var textBoxThickness = Assert.IsType<TextBox>(textBoxBar.FindName("BorderThicknessBox"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && rectCloudBar.Visibility == Visibility.Collapsed
                        && textBoxThickness.Text == InvariantNumber.Text(SurfaceText.FallbackThickness));
                    textBoxThickness.Text = InvariantNumber.Text(5);
                    textBoxThickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.Thickness", InvariantNumber.Text(5)), 10000);
                    var textBoxFillOpacity = Assert.IsType<TextBox>(textBoxBar.FindName("FillOpacityBox"));
                    textBoxFillOpacity.Text = InvariantNumber.Text(30);
                    textBoxFillOpacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.FillOpacity", InvariantNumber.Text(30)), 10000);
                    var bold = Assert.IsType<Button>(textBoxBar.FindName("BoldButton"));
                    bold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.Bold", true.ToString()), 10000);
                    var center = Assert.IsType<Button>(textBoxBar.FindName("AlignCenterButton"));
                    center.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.HorizontalAlignment", HorizontalAlignment.Center.ToString()), 10000);
                    var vertical = Assert.IsType<ComboBox>(textBoxBar.FindName("VerticalAlignmentBox"));
                    vertical.SelectedIndex = 2;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.VerticalAlignment", VerticalAlignment.Bottom.ToString()), 10000);

                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible
                        && textBoxBar.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var calloutBar = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    var borderThicknessBox = Assert.IsType<TextBox>(calloutBar.FindName("BorderThicknessBox"));
                    ViewerTestHost.Until(() => calloutBar.Visibility == Visibility.Visible);
                    borderThicknessBox.Text = InvariantNumber.Text(7);
                    borderThicknessBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Callout.Thickness", InvariantNumber.Text(7)), 10000);

                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var highlightBar = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    var highlightOpacity = Assert.IsType<TextBox>(highlightBar.FindName("OpacityBox"));
                    ViewerTestHost.Until(() => highlightBar.Visibility == Visibility.Visible
                        && highlightOpacity.Text == InvariantNumber.Text(SurfaceHighlightDefaults.Percent(SurfaceHighlightDefaults.FallbackOpacity)));
                    highlightOpacity.Text = InvariantNumber.Text(80);
                    highlightOpacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Highlight.Opacity", InvariantNumber.Text(0.8)), 10000);

                    Assert.IsType<Button>(window.FindName("StrikeThroughButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<StrikePropertyBar>(window.FindName("StrikePropertyBar")).Visibility == Visibility.Visible
                        && highlightBar.Visibility == Visibility.Collapsed);

                    window.UpdateLayout();
                    Assert.Equal(height, bar.ActualHeight);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Typewriter_property_bar_uses_icons_for_style_and_horizontal_alignment()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible
                        && Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar")).Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar")).Visibility);
                    var fontBox = Assert.IsType<ComboBox>(typewriterBar.FindName("FontBox"));
                    Assert.Equal("Helvetica", Assert.IsType<ComboBoxItem>(fontBox.SelectedItem).Content);
                    Assert.Equal(InvariantNumber.Text(SurfaceText.FallbackSize), TypewriterFontSize(typewriterBar).Text);
                    var colorButton = Assert.IsType<Button>(typewriterBar.FindName("ColorSwatch"));
                    window.UpdateLayout();
                    var controlHeight = Assert.IsType<double>(window.FindResource("App.PropertyControlHeight"));
                    Assert.Null(FindTypewriterLabel(typewriterBar, "Text color"));
                    Assert.Equal(fontBox.ActualHeight, colorButton.Height);
                    Assert.Equal(colorButton.Height, colorButton.Width);
                    Assert.Equal(controlHeight, fontBox.ActualHeight);
                    Assert.Equal(controlHeight, TypewriterFontSize(typewriterBar).ActualHeight);
                    Assert.Equal(controlHeight, colorButton.ActualHeight);
                    Assert.Equal(Colors.Black, Assert.IsType<SolidColorBrush>(colorButton.Background).Color);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<System.Windows.Shapes.Line>(typewriterBar.FindName("ColorSwatchTransparentMark")).Visibility);
                    AssertTypewriterIcon(typewriterBar, "BoldButton", "icon-bold.png");
                    AssertTypewriterIcon(typewriterBar, "ItalicButton", "icon-italic.png");
                    AssertTypewriterIcon(typewriterBar, "UnderlineButton", "icon-underline.png");
                    AssertTypewriterIcon(typewriterBar, "AlignLeftButton", "icon-align-left.png");
                    AssertTypewriterIcon(typewriterBar, "AlignCenterButton", "icon-align-center.png");
                    AssertTypewriterIcon(typewriterBar, "AlignRightButton", "icon-align-right.png");
                    Assert.Equal(controlHeight, Assert.IsType<Button>(typewriterBar.FindName("BoldButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(typewriterBar.FindName("ItalicButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(typewriterBar.FindName("UnderlineButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(typewriterBar.FindName("AlignLeftButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(typewriterBar.FindName("AlignCenterButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(typewriterBar.FindName("AlignRightButton")).ActualHeight);

                    var bold = Assert.IsType<Button>(typewriterBar.FindName("BoldButton"));
                    bold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Typewriter.Bold", true.ToString()), 10000);
                    var center = Assert.IsType<Button>(typewriterBar.FindName("AlignCenterButton"));
                    center.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Typewriter.HorizontalAlignment", HorizontalAlignment.Center.ToString()), 10000);

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && typewriterBar.Visibility == Visibility.Collapsed);
                    Assert.Null(FindLabel(textBoxBar, "Font"));
                    Assert.Null(FindLabel(textBoxBar, "Size"));
                    Assert.Null(FindLabel(textBoxBar, "Bold"));
                    Assert.Null(FindLabel(textBoxBar, "Text color"));
                    Assert.Null(FindLabel(textBoxBar, "Border color"));
                    Assert.Null(FindLabel(textBoxBar, "Fill color"));
                    window.UpdateLayout();
                    var labelFontSize = Assert.IsType<double>(window.FindResource("App.MarkupLabelFontSize"));
                    var borderLabel = Assert.IsType<TextBlock>(FindLabel(textBoxBar, "Border"));
                    var fillLabel = Assert.IsType<TextBlock>(FindLabel(textBoxBar, "Fill"));
                    Assert.Equal(labelFontSize, borderLabel.FontSize);
                    Assert.Equal(labelFontSize, fillLabel.FontSize);
                    Assert.Equal(VerticalAlignment.Center, borderLabel.VerticalAlignment);
                    Assert.Equal(VerticalAlignment.Center, fillLabel.VerticalAlignment);
                    var labelMargin = Assert.IsType<Thickness>(window.FindResource("App.PropertyLabelMargin"));
                    var itemMargin = Assert.IsType<Thickness>(window.FindResource("App.ItemMargin"));
                    Assert.Equal(itemMargin.Left, labelMargin.Right);
                    Assert.Equal(labelMargin, borderLabel.Margin);
                    Assert.Equal(labelMargin, fillLabel.Margin);
                    var borderSwatch = Assert.IsType<Button>(textBoxBar.FindName("BorderColorSwatch"));
                    var fillSwatch = Assert.IsType<Button>(textBoxBar.FindName("FillColorSwatch"));
                    Assert.True(borderLabel.TranslatePoint(new Point(0, 0), textBoxBar).X < borderSwatch.TranslatePoint(new Point(0, 0), textBoxBar).X);
                    Assert.True(fillLabel.TranslatePoint(new Point(0, 0), textBoxBar).X < fillSwatch.TranslatePoint(new Point(0, 0), textBoxBar).X);
                    Assert.InRange(
                        Math.Abs(
                            borderSwatch.TranslatePoint(new Point(0, 0), textBoxBar).X
                                - (borderLabel.TranslatePoint(new Point(0, 0), textBoxBar).X + borderLabel.ActualWidth)
                                - labelMargin.Right),
                        0,
                        1);
                    Assert.InRange(
                        Math.Abs(
                            fillSwatch.TranslatePoint(new Point(0, 0), textBoxBar).X
                                - (fillLabel.TranslatePoint(new Point(0, 0), textBoxBar).X + fillLabel.ActualWidth)
                                - labelMargin.Right),
                        0,
                        1);
                    Assert.InRange(
                        Math.Abs(
                            borderSwatch.TranslatePoint(new Point(0, borderSwatch.ActualHeight / 2), textBoxBar).Y
                            - borderLabel.TranslatePoint(new Point(0, borderLabel.ActualHeight / 2), textBoxBar).Y),
                        0,
                        1);
                    Assert.InRange(
                        Math.Abs(
                            fillSwatch.TranslatePoint(new Point(0, fillSwatch.ActualHeight / 2), textBoxBar).Y
                            - fillLabel.TranslatePoint(new Point(0, fillLabel.ActualHeight / 2), textBoxBar).Y),
                        0,
                        1);
                    Assert.Null(FindLabel(typewriterBar, "Border"));
                    Assert.Null(FindLabel(typewriterBar, "Fill"));
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var rectCloudBar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    Assert.NotNull(FindLabel(rectCloudBar, "Border"));
                    Assert.NotNull(FindLabel(rectCloudBar, "Fill"));
                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible);
                    Assert.Equal(controlHeight, Assert.IsType<ComboBox>(textBoxBar.FindName("FontBox")).ActualHeight);
                    Assert.Equal(controlHeight, TextBoxFontSize(textBoxBar).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("BoldButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("ItalicButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("UnderlineButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("AlignLeftButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("AlignCenterButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("AlignRightButton")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<ComboBox>(textBoxBar.FindName("VerticalAlignmentBox")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<TextBox>(textBoxBar.FindName("BorderThicknessBox")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<TextBox>(textBoxBar.FindName("FillOpacityBox")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("TextColorSwatch")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("BorderColorSwatch")).ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<Button>(textBoxBar.FindName("FillColorSwatch")).ActualHeight);
                    AssertTextBoxColorButton(textBoxBar, "TextColorSwatch");
                    AssertTextBoxColorButton(textBoxBar, "BorderColorSwatch");
                    AssertTextBoxColorButton(textBoxBar, "FillColorSwatch");
                    AssertTypewriterIcon(textBoxBar, "BoldButton", "icon-bold.png");
                    Assert.Equal(3, Assert.IsType<ComboBox>(textBoxBar.FindName("VerticalAlignmentBox")).Items.Count);

                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var calloutBar = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    ViewerTestHost.Until(() => calloutBar.Visibility == Visibility.Visible
                        && textBoxBar.Visibility == Visibility.Collapsed);
                    window.UpdateLayout();
                    var calloutBorderLabel = Assert.IsType<TextBlock>(FindLabel(calloutBar, "Border"));
                    var calloutFillLabel = Assert.IsType<TextBlock>(FindLabel(calloutBar, "Fill"));
                    Assert.Equal(labelFontSize, calloutBorderLabel.FontSize);
                    Assert.Equal(labelFontSize, calloutFillLabel.FontSize);
                    Assert.Equal(VerticalAlignment.Center, calloutBorderLabel.VerticalAlignment);
                    Assert.Equal(VerticalAlignment.Center, calloutFillLabel.VerticalAlignment);
                    Assert.Equal(labelMargin, calloutBorderLabel.Margin);
                    Assert.Equal(labelMargin, calloutFillLabel.Margin);
                    var calloutBorderSwatch = Assert.IsType<Button>(calloutBar.FindName("BorderColorSwatch"));
                    var calloutFillSwatch = Assert.IsType<Button>(calloutBar.FindName("FillColorSwatch"));
                    Assert.True(calloutBorderLabel.TranslatePoint(new Point(0, 0), calloutBar).X < calloutBorderSwatch.TranslatePoint(new Point(0, 0), calloutBar).X);
                    Assert.True(calloutFillLabel.TranslatePoint(new Point(0, 0), calloutBar).X < calloutFillSwatch.TranslatePoint(new Point(0, 0), calloutBar).X);
                    Assert.InRange(
                        Math.Abs(
                            calloutBorderSwatch.TranslatePoint(new Point(0, 0), calloutBar).X
                                - (calloutBorderLabel.TranslatePoint(new Point(0, 0), calloutBar).X + calloutBorderLabel.ActualWidth)
                                - labelMargin.Right),
                        0,
                        1);
                    Assert.InRange(
                        Math.Abs(
                            calloutFillSwatch.TranslatePoint(new Point(0, 0), calloutBar).X
                                - (calloutFillLabel.TranslatePoint(new Point(0, 0), calloutBar).X + calloutFillLabel.ActualWidth)
                                - labelMargin.Right),
                        0,
                        1);
                    Assert.InRange(
                        Math.Abs(
                            calloutBorderSwatch.TranslatePoint(new Point(0, calloutBorderSwatch.ActualHeight / 2), calloutBar).Y
                            - calloutBorderLabel.TranslatePoint(new Point(0, calloutBorderLabel.ActualHeight / 2), calloutBar).Y),
                        0,
                        1);
                    Assert.InRange(
                        Math.Abs(
                            calloutFillSwatch.TranslatePoint(new Point(0, calloutFillSwatch.ActualHeight / 2), calloutBar).Y
                            - calloutFillLabel.TranslatePoint(new Point(0, calloutFillLabel.ActualHeight / 2), calloutBar).Y),
                        0,
                        1);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Arrow_rectangle_and_cloud_property_bars_show_the_new_groups()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var rectCloudBar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible);
                    var thickness = RectCloudThickness(window);
                    window.UpdateLayout();
                    var controlHeight = Assert.IsType<double>(window.FindResource("App.PropertyControlHeight"));
                    var labelFontSize = Assert.IsType<double>(window.FindResource("App.MarkupLabelFontSize"));
                    var labelMargin = Assert.IsType<Thickness>(window.FindResource("App.PropertyLabelMargin"));
                    var rectangleBorderLabel = Assert.IsType<TextBlock>(FindLabel(rectCloudBar, "Border"));
                    var rectangleFillLabel = Assert.IsType<TextBlock>(FindLabel(rectCloudBar, "Fill"));
                    Assert.Equal(labelFontSize, rectangleBorderLabel.FontSize);
                    Assert.Equal(labelFontSize, rectangleFillLabel.FontSize);
                    Assert.Equal(VerticalAlignment.Center, rectangleBorderLabel.VerticalAlignment);
                    Assert.Equal(VerticalAlignment.Center, rectangleFillLabel.VerticalAlignment);
                    Assert.Equal(labelMargin, rectangleBorderLabel.Margin);
                    Assert.Equal(labelMargin, rectangleFillLabel.Margin);
                    var rectangleBorderSwatch = Assert.IsType<Button>(rectCloudBar.FindName("ColorSwatch"));
                    var rectangleFillSwatch = Assert.IsType<Button>(rectCloudBar.FindName("FillColorSwatch"));
                    Assert.True(rectangleBorderLabel.TranslatePoint(new Point(0, 0), rectCloudBar).X < rectangleBorderSwatch.TranslatePoint(new Point(0, 0), rectCloudBar).X);
                    Assert.True(rectangleFillLabel.TranslatePoint(new Point(0, 0), rectCloudBar).X < rectangleFillSwatch.TranslatePoint(new Point(0, 0), rectCloudBar).X);
                    Assert.Equal(controlHeight, rectangleBorderSwatch.ActualHeight);
                    Assert.Equal(controlHeight, rectangleFillSwatch.ActualHeight);
                    Assert.Equal(controlHeight, thickness.ActualHeight);
                    Assert.Equal(controlHeight, Assert.IsType<TextBox>(rectCloudBar.FindName("FillOpacityBox")).ActualHeight);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(rectCloudBar.FindName("ScallopGroup")).Visibility);
                    Assert.False(Assert.IsType<TextBlock>(FindLabel(rectCloudBar, "Scallop")).IsVisible);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var shapeBar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    ViewerTestHost.Until(() => shapeBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<StackPanel>(shapeBar.FindName("ArrowSizeGroup")).Visibility);
                    Assert.False(Assert.IsType<TextBlock>(FindLabel(shapeBar, "Arrow Size")).IsVisible);

                    Assert.IsType<Button>(window.FindName("ArrowButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var arrowSizeGroup = Assert.IsType<StackPanel>(shapeBar.FindName("ArrowSizeGroup"));
                    var arrowSizeBox = Assert.IsType<TextBox>(shapeBar.FindName("ArrowSizeBox"));
                    ViewerTestHost.Until(() => arrowSizeGroup.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    var arrowSizeLabel = Assert.IsType<TextBlock>(FindLabel(shapeBar, "Arrow Size"));
                    Assert.Equal(labelFontSize, arrowSizeLabel.FontSize);
                    Assert.Equal(VerticalAlignment.Center, arrowSizeLabel.VerticalAlignment);
                    Assert.Equal(labelMargin, arrowSizeLabel.Margin);
                    Assert.Equal(controlHeight, arrowSizeBox.ActualHeight);
                    Assert.Equal(controlHeight, ShapeThickness(window).ActualHeight);
                    Assert.True(arrowSizeLabel.TranslatePoint(new Point(0, 0), shapeBar).X < arrowSizeBox.TranslatePoint(new Point(0, 0), shapeBar).X);
                    Assert.Null(FindLabel(shapeBar, "Border"));
                    Assert.Null(FindLabel(shapeBar, "Fill"));

                    Assert.IsType<Button>(window.FindName("CloudButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var scallopGroup = Assert.IsType<StackPanel>(rectCloudBar.FindName("ScallopGroup"));
                    var invertButton = Assert.IsType<Button>(rectCloudBar.FindName("InvertButton"));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible
                        && scallopGroup.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    var cloudBorderLabel = Assert.IsType<TextBlock>(FindLabel(rectCloudBar, "Border"));
                    var cloudFillLabel = Assert.IsType<TextBlock>(FindLabel(rectCloudBar, "Fill"));
                    var scallopLabel = Assert.IsType<TextBlock>(FindLabel(rectCloudBar, "Scallop"));
                    Assert.Equal(labelFontSize, cloudBorderLabel.FontSize);
                    Assert.Equal(labelFontSize, cloudFillLabel.FontSize);
                    Assert.Equal(labelFontSize, scallopLabel.FontSize);
                    Assert.Equal(VerticalAlignment.Center, scallopLabel.VerticalAlignment);
                    Assert.Equal(labelMargin, cloudBorderLabel.Margin);
                    Assert.Equal(labelMargin, cloudFillLabel.Margin);
                    Assert.Equal(labelMargin, scallopLabel.Margin);
                    var scallopBox = Assert.IsType<TextBox>(rectCloudBar.FindName("ScallopBox"));
                    Assert.True(scallopLabel.TranslatePoint(new Point(0, 0), rectCloudBar).X < scallopBox.TranslatePoint(new Point(0, 0), rectCloudBar).X);
                    Assert.True(scallopBox.TranslatePoint(new Point(0, 0), rectCloudBar).X < invertButton.TranslatePoint(new Point(0, 0), rectCloudBar).X);
                    Assert.Equal(controlHeight, scallopBox.ActualHeight);
                    Assert.Equal(controlHeight, invertButton.ActualHeight);
                    Assert.Equal(controlHeight, invertButton.ActualWidth);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Typewriter_color_button_shows_transparent_with_a_black_border_and_diagonal_red_line()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var settings = new UIPersistence(path);
                ViewerTestHost.Await(settings.SaveAsync("Surface.Typewriter.Color", Colors.Transparent.ToString()));
                var window = new SurfaceHostWindow(settings, new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    var colorButton = Assert.IsType<Button>(typewriterBar.FindName("ColorSwatch"));
                    var mark = Assert.IsType<System.Windows.Shapes.Line>(typewriterBar.FindName("ColorSwatchTransparentMark"));
                    ViewerTestHost.Until(() => mark.Visibility == Visibility.Visible);
                    Assert.Equal(Brushes.Transparent, colorButton.Background);
                    Assert.Equal(Brushes.Black, colorButton.BorderBrush);
                    Assert.Equal(Colors.Red, Assert.IsType<SolidColorBrush>(mark.Stroke).Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Text_box_fill_color_button_shows_transparent_with_a_black_border_and_diagonal_red_line()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    var colorButton = Assert.IsType<Button>(textBoxBar.FindName("FillColorSwatch"));
                    var mark = Assert.IsType<System.Windows.Shapes.Line>(textBoxBar.FindName("FillColorSwatchTransparentMark"));
                    ViewerTestHost.Until(() => mark.Visibility == Visibility.Visible);
                    Assert.Equal(Brushes.Transparent, colorButton.Background);
                    Assert.Equal(Brushes.Black, colorButton.BorderBrush);
                    Assert.Equal(Colors.Red, Assert.IsType<SolidColorBrush>(mark.Stroke).Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Typewriter_color_button_opens_the_palette_and_commits_the_chosen_color()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("TypewriterButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var typewriterBar = Assert.IsType<TypewriterPropertyBar>(window.FindName("TypewriterPropertyBar"));
                    ViewerTestHost.Until(() => typewriterBar.Visibility == Visibility.Visible);
                    var colorButton = Assert.IsType<Button>(typewriterBar.FindName("ColorSwatch"));
                    colorButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var palette = OpenColorPalette();
                    Assert.Equal(Visibility.Visible, palette.NoColorVisibility);
                    palette.Color = Colors.Red;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Typewriter.Color", Colors.Red.ToString()), 10000);
                    Assert.Equal(Colors.Red, Assert.IsType<SolidColorBrush>(colorButton.Background).Color);
                    colorButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    palette = OpenColorPalette();
                    palette.Color = Colors.Transparent;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Typewriter.Color", Colors.Transparent.ToString()), 10000);
                    var mark = Assert.IsType<System.Windows.Shapes.Line>(typewriterBar.FindName("ColorSwatchTransparentMark"));
                    ViewerTestHost.Until(() => mark.Visibility == Visibility.Visible);
                    Assert.Equal(Brushes.Transparent, colorButton.Background);
                    Assert.Equal(Brushes.Black, colorButton.BorderBrush);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Text_box_color_buttons_open_the_palette_and_commit_the_chosen_color()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible);
                    var textColor = Assert.IsType<Button>(textBoxBar.FindName("TextColorSwatch"));
                    textColor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var palette = OpenColorPalette();
                    Assert.Equal(Visibility.Visible, palette.NoColorVisibility);
                    palette.Color = Colors.Blue;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.Color", Colors.Blue.ToString()), 10000);
                    Assert.Equal(Colors.Blue, Assert.IsType<SolidColorBrush>(textColor.Background).Color);
                    var fillColor = Assert.IsType<Button>(textBoxBar.FindName("FillColorSwatch"));
                    fillColor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    palette = OpenColorPalette();
                    palette.Color = Colors.Yellow;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.FillColor", Colors.Yellow.ToString()), 10000);
                    Assert.Equal(Colors.Yellow, Assert.IsType<SolidColorBrush>(fillColor.Background).Color);
                    fillColor.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    palette = OpenColorPalette();
                    palette.Color = Colors.Transparent;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.FillColor", Colors.Transparent.ToString()), 10000);
                    var mark = Assert.IsType<System.Windows.Shapes.Line>(textBoxBar.FindName("FillColorSwatchTransparentMark"));
                    ViewerTestHost.Until(() => mark.Visibility == Visibility.Visible);
                    Assert.Equal(Brushes.Transparent, fillColor.Background);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Property_bar_shows_fill_percent_commits_on_enter_and_keeps_border_off_text()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var rectCloudBar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible);
                    var thickness = RectCloudThickness(window);
                    AssertFillPercent(rectCloudBar);

                    var fill = Assert.IsType<Button>(rectCloudBar.FindName("FillColorSwatch"));
                    fill.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    OpenColorPalette().Color = Colors.Yellow;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Rectangle.FillColor", Colors.Yellow.ToString())
                        && SavedThickness(path, "Surface.Rectangle.FillOpacity", InvariantNumber.Text(SurfaceCallout.MaximumOpacity)), 10000);
                    Assert.Equal(Colors.Red.ToString(), ReadSaved(path, "Surface.Rectangle.Color"));

                    thickness.Focus();
                    Assert.True(thickness.IsKeyboardFocused);
                    thickness.Text = InvariantNumber.Text(8);
                    RaiseKey(thickness, Key.Enter);
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Rectangle.Thickness", InvariantNumber.Text(8)), 10000);

                    var fillOpacity = Assert.IsType<TextBox>(rectCloudBar.FindName("FillOpacityBox"));
                    fillOpacity.Focus();
                    Assert.True(fillOpacity.IsKeyboardFocused);
                    fillOpacity.Text = InvariantNumber.Text(55);
                    RaiseKey(fillOpacity, Key.Enter);
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Rectangle.FillOpacity", InvariantNumber.Text(55)), 10000);

                    Assert.IsType<Button>(window.FindName("CloudButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => rectCloudBar.Visibility == Visibility.Visible
                        && Assert.IsType<StackPanel>(rectCloudBar.FindName("ScallopGroup")).Visibility == Visibility.Visible);
                    AssertFillPercent(rectCloudBar);
                    Assert.IsType<Button>(rectCloudBar.FindName("FillColorSwatch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    OpenColorPalette().Color = Colors.Lime;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Cloud.FillColor", Colors.Lime.ToString())
                        && SavedThickness(path, "Surface.Cloud.FillOpacity", InvariantNumber.Text(SurfaceCallout.MaximumOpacity)), 10000);
                    Assert.Equal(Colors.Red.ToString(), ReadSaved(path, "Surface.Cloud.Color"));

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    AssertFillPercent(textBoxBar);
                    var textColor = Assert.IsType<Button>(textBoxBar.FindName("TextColorSwatch"));
                    var border = Assert.IsType<Button>(textBoxBar.FindName("BorderColorSwatch"));
                    border.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    OpenColorPalette().Color = Colors.Blue;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.BorderColor", Colors.Blue.ToString()), 10000);
                    Assert.Equal(Colors.Black.ToString(), ReadSaved(path, "Surface.TextBox.Color"));
                    Assert.Equal(Colors.Black, Assert.IsType<SolidColorBrush>(textColor.Background).Color);
                    Assert.Equal(Colors.Blue, Assert.IsType<SolidColorBrush>(border.Background).Color);

                    Assert.IsType<Button>(textBoxBar.FindName("FillColorSwatch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    OpenColorPalette().Color = Colors.Aqua;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.FillColor", Colors.Aqua.ToString())
                        && SavedThickness(path, "Surface.TextBox.FillOpacity", InvariantNumber.Text(SurfaceCallout.MaximumOpacity)), 10000);
                    Assert.Equal(Colors.Black.ToString(), ReadSaved(path, "Surface.TextBox.Color"));
                    Assert.Equal(Colors.Blue.ToString(), ReadSaved(path, "Surface.TextBox.BorderColor"));

                    var fontSize = Assert.IsType<TextBox>(textBoxBar.FindName("FontSizeBox"));
                    fontSize.Focus();
                    Assert.True(fontSize.IsKeyboardFocused);
                    fontSize.Text = InvariantNumber.Text(18);
                    RaiseKey(fontSize, Key.Enter);
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.TextBox.FontSize", InvariantNumber.Text(18)), 10000);
                    Assert.Equal(Colors.Black.ToString(), ReadSaved(path, "Surface.TextBox.Color"));

                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var calloutBar = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    ViewerTestHost.Until(() => calloutBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    AssertFillPercent(calloutBar);
                    var calloutText = Assert.IsType<Button>(calloutBar.FindName("TextColorSwatch"));
                    var calloutBorder = Assert.IsType<Button>(calloutBar.FindName("BorderColorSwatch"));
                    calloutBorder.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    OpenColorPalette().Color = Colors.Green;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Callout.BorderColor", Colors.Green.ToString()), 10000);
                    Assert.Equal(Colors.Black.ToString(), ReadSaved(path, "Surface.Callout.TextColor"));
                    Assert.Equal(Colors.Black, Assert.IsType<SolidColorBrush>(calloutText.Background).Color);
                    Assert.Equal(Colors.Green, Assert.IsType<SolidColorBrush>(calloutBorder.Background).Color);

                    Assert.IsType<Button>(calloutBar.FindName("FillColorSwatch")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    OpenColorPalette().Color = Colors.Orange;
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Callout.FillColor", Colors.Orange.ToString())
                        && SavedThickness(path, "Surface.Callout.FillOpacity", InvariantNumber.Text(SurfaceCallout.MaximumOpacity)), 10000);
                    Assert.Equal(Colors.Black.ToString(), ReadSaved(path, "Surface.Callout.TextColor"));
                    Assert.Equal(Colors.Green.ToString(), ReadSaved(path, "Surface.Callout.BorderColor"));

                    var calloutThickness = Assert.IsType<TextBox>(calloutBar.FindName("BorderThicknessBox"));
                    calloutThickness.Focus();
                    Assert.True(calloutThickness.IsKeyboardFocused);
                    calloutThickness.Text = InvariantNumber.Text(7);
                    RaiseKey(calloutThickness, Key.Enter);
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Callout.Thickness", InvariantNumber.Text(7)), 10000);

                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var highlightBar = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    var highlightOpacity = Assert.IsType<TextBox>(highlightBar.FindName("OpacityBox"));
                    ViewerTestHost.Until(() => highlightBar.Visibility == Visibility.Visible);
                    window.UpdateLayout();
                    AssertFillPercent(highlightBar, "OpacityBox");
                    Assert.False(highlightOpacity.IsReadOnly);
                    highlightOpacity.Focus();
                    Assert.True(highlightOpacity.IsKeyboardFocused);
                    highlightOpacity.Text = InvariantNumber.Text(50);
                    RaiseKey(highlightOpacity, Key.Enter);
                    ViewerTestHost.Until(() => SavedThickness(path, "Surface.Highlight.Opacity", InvariantNumber.Text(0.5)), 10000);
                    highlightOpacity.Text = InvariantNumber.Text(101);
                    highlightOpacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => highlightOpacity.Text == InvariantNumber.Text(50));
                    Assert.Equal(InvariantNumber.Text(0.5), ReadSaved(path, "Surface.Highlight.Opacity"));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Property_bar_text_selects_all_on_focus_and_click()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var thickness = RectCloudThickness(window);
                    ViewerTestHost.Until(() => thickness.IsVisible && thickness.Text.Length > 0);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).Focus();
                    Assert.False(thickness.IsKeyboardFocusWithin);
                    RaiseClick(thickness);
                    Assert.True(thickness.IsKeyboardFocused);
                    Assert.Equal(0, thickness.SelectionStart);
                    Assert.Equal(thickness.Text.Length, thickness.SelectionLength);

                    thickness.CaretIndex = 0;
                    Assert.Equal(0, thickness.SelectionLength);
                    RaiseClick(thickness);
                    Assert.Equal(thickness.Text.Length, thickness.SelectionLength);

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var fontSize = TextBoxFontSize(textBoxBar);
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible && fontSize.Text.Length > 0);
                    fontSize.Focus();
                    Assert.True(fontSize.IsKeyboardFocused);
                    Assert.Equal(fontSize.Text.Length, fontSize.SelectionLength);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Property_bar_updates_the_live_editor_while_it_stays_open()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(120, 110)));
                    view.Release(ViewPoint(view, new Point(220, 160)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    var box = Assert.IsType<TextBoxMarkup>(Assert.Single(session.Markup.Items));
                    var editor = FindTypewriterEditor(window);
                    editor.Text = "Live";
                    Assert.Equal(Brushes.Transparent, editor.Background);

                    var bold = Assert.IsType<Button>(textBoxBar.FindName("BoldButton"));
                    bold.Focus();
                    bold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => box.Bold && editor.FontWeight == FontWeights.Bold && session.Pages[1].IsEditing);

                    var italic = Assert.IsType<Button>(textBoxBar.FindName("ItalicButton"));
                    italic.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => box.Italic && editor.FontStyle == FontStyles.Italic && session.Pages[1].IsEditing);

                    var underline = Assert.IsType<Button>(textBoxBar.FindName("UnderlineButton"));
                    underline.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => box.Underline
                        && editor.TextDecorations == TextDecorations.Underline
                        && session.Pages[1].IsEditing);

                    var center = Assert.IsType<Button>(textBoxBar.FindName("AlignCenterButton"));
                    center.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => box.HorizontalAlignment == HorizontalAlignment.Center
                        && editor.TextAlignment == TextAlignment.Center
                        && session.Pages[1].IsEditing);

                    var fillOpacity = Assert.IsType<TextBox>(textBoxBar.FindName("FillOpacityBox"));
                    fillOpacity.Text = InvariantNumber.Text(40);
                    fillOpacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => box.FillOpacity == 40 && session.Pages[1].IsEditing);
                    Assert.Equal(Brushes.Transparent, editor.Background);

                    var borderThickness = Assert.IsType<TextBox>(textBoxBar.FindName("BorderThicknessBox"));
                    borderThickness.Text = InvariantNumber.Text(5);
                    borderThickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => box.Thickness == 5 && session.Pages[1].IsEditing);
                    Assert.True(session.Pages[1].IsEditing);
                    Assert.Equal("Live", editor.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_strike_through_tool_shows_color_and_thickness()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    var stroke = Assert.IsType<StrikePropertyBar>(window.FindName("StrikePropertyBar"));
                    var text = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var callout = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    Assert.IsType<Button>(window.FindName("StrikeThroughButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var thickness = Assert.IsType<TextBox>(stroke.FindName("ThicknessBox"));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible
                        && thickness.Text == InvariantNumber.Text(SurfaceStroke.FallbackThickness));
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(Visibility.Collapsed, text.Visibility);
                    Assert.Equal(Visibility.Collapsed, callout.Visibility);
                    var swatch = Assert.IsType<SolidColorBrush>(Assert.IsType<Button>(stroke.FindName("ColorSwatch")).Background);
                    Assert.Equal(Colors.Red, swatch.Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Highlight_and_strike_through_draw_at_the_hardcoded_band_offset()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    Assert.Null(window.FindName("BandOffsetProperties"));
                    Assert.Null(window.FindName("BandOffsetBox"));

                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar")).Visibility == Visibility.Visible
                        && session.FragmentReads > 0);
                    var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                    var hello = Assert.Single(fragments);
                    var start = ViewPoint(view, new Point(hello.Bounds.Left, Center(hello.Bounds).Y));
                    var end = ViewPoint(view, new Point(hello.Bounds.Right, Center(hello.Bounds).Y));
                    ArmHighlight(view, session.Pages[1], start);
                    view.Move(end);
                    view.Release(end);
                    var highlight = Assert.IsType<HighlightMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    var highlightBand = Assert.Single(highlight.Bands);
                    Assert.Equal(hello.Bounds.Top, highlightBand.Top, 3);
                    var fill = Assert.IsType<GeometryDrawing>(Assert.Single(session.Pages[1].Layer.Highlights.Children));
                    var drawnFill = Assert.IsType<RectangleGeometry>(fill.Geometry).Rect;
                    Assert.Equal(BandOffset.Apply(highlightBand), drawnFill);
                    Assert.Equal(highlightBand.Top + ((0.74 - 0.5) * highlightBand.Height), drawnFill.Top, 3);
                    Assert.Equal(highlightBand.Height, drawnFill.Height, 3);

                    Assert.IsType<Button>(window.FindName("StrikeThroughButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<StrikePropertyBar>(window.FindName("StrikePropertyBar")).Visibility == Visibility.Visible);
                    var strikeStart = ViewPoint(view, new Point(hello.Bounds.Left - 8, Center(hello.Bounds).Y));
                    ArmHighlight(view, session.Pages[1], strikeStart);
                    view.Move(end);
                    view.Release(end);
                    var strike = Assert.IsType<StrikeThroughMarkup>(session.Pages[1].Layer.Items[1]);
                    var strikeBand = Assert.Single(strike.Bands);
                    Assert.Equal(hello.Bounds.Top, strikeBand.Top, 3);
                    var createdStroke = Assert.IsType<GeometryDrawing>(Assert.Single(session.Pages[1].Layer.Marks.Children));
                    var drawnStroke = BandOffset.Apply(strikeBand);
                    Assert.Equal(drawnStroke.Top + (drawnStroke.Height / 2), Assert.IsType<LineGeometry>(createdStroke.Geometry).StartPoint.Y, 3);
                    Assert.Equal(strikeBand.Top + (0.74 * strikeBand.Height), Assert.IsType<LineGeometry>(createdStroke.Geometry).StartPoint.Y, 3);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Highlight_commit_exits_to_idle_without_selection()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                })
                .AddPage(page => page.AddText("Next", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var highlightButton = Assert.IsType<Button>(window.FindName("HighlightButton"));
                    var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    var idleTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground"));

                    highlightButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => highlight.Visibility == Visibility.Visible && session.FragmentReads > 0);
                    var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                    var hello = fragments[0];
                    var world = fragments[1];
                    var click = ViewPoint(view, Center(hello.Bounds));
                    var start = ViewPoint(view, Center(hello.Bounds));
                    var end = ViewPoint(view, Center(world.Bounds));
                    ArmHighlight(view, session.Pages[1], start);
                    view.Release(start);
                    view.Press(click, 1);
                    view.Release(click);
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.True(ReferenceEquals(highlightButton.Background, activeTool));
                    Assert.Equal(Visibility.Visible, highlight.Visibility);

                    view.Press(ViewPoint(view, new Point(20, 20)), 1);
                    view.Release(ViewPoint(view, new Point(48, 48)));
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.True(ReferenceEquals(highlightButton.Background, activeTool));

                    view.Press(start, 1);
                    view.Move(end);
                    Assert.True(session.Pages[1].Pending);
                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.Null(session.Pages[1].Selected);
                    ViewerTestHost.Until(() => ReferenceEquals(highlightButton.Background, idleTool));
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);

                    highlightButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => highlight.Visibility == Visibility.Visible);
                    ArmHighlight(view, session.Pages[1], start);
                    view.Move(end);
                    Assert.True(session.Pages[1].Pending);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.False(session.Page(1).Pending);
                    Assert.Empty(session.Page(1).Layer.Items);
                    Assert.Null(session.Page(1).Selected);
                    ViewerTestHost.Until(() => ReferenceEquals(highlightButton.Background, idleTool));

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    highlightButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => highlight.Visibility == Visibility.Visible);
                    ArmHighlight(view, session.Pages[1], start);
                    view.Move(end);
                    view.Release(end);
                    var markup = Assert.IsType<HighlightMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Single(markup.Bands);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    ViewerTestHost.Until(() => ReferenceEquals(highlightButton.Background, idleTool));
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(Colors.Yellow, markup.Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Strike_through_commit_exits_to_idle_without_selection()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page =>
                {
                    page.AddText("Hello", 72, 520, "Helvetica", 12);
                    page.AddText("World", 160, 520, "Helvetica", 12);
                })
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var strikeButton = Assert.IsType<Button>(window.FindName("StrikeThroughButton"));
                    var stroke = Assert.IsType<StrikePropertyBar>(window.FindName("StrikePropertyBar"));
                    var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    var idleTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground"));

                    strikeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible && session.FragmentReads > 0);
                    var fragments = ViewerTestHost.Await(session.FragmentsAsync(1));
                    var hello = fragments[0];
                    var world = fragments[1];
                    var start = ViewPoint(view, Center(hello.Bounds));
                    var end = ViewPoint(view, Center(world.Bounds));
                    ArmHighlight(view, session.Pages[1], start);
                    view.Move(end);
                    view.Release(end);
                    var markup = Assert.IsType<StrikeThroughMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Single(markup.Bands);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    Assert.Empty(session.Pages[1].Layer.Highlights.Children);
                    Assert.Single(session.Pages[1].Layer.Marks.Children);
                    ViewerTestHost.Until(() => ReferenceEquals(strikeButton.Background, idleTool));
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    Assert.Equal(Visibility.Collapsed, highlight.Visibility);
                    Assert.Equal(Colors.Red, markup.Color);
                    Assert.Equal(SurfaceStroke.FallbackThickness, markup.Thickness);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Property_bar_stays_visible_across_tool_changes()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var bar = Assert.IsType<Border>(window.FindName("PropertiesBar"));
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);

                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(90, 100)));
                    view.Release(ViewPoint(view, new Point(140, 160)));
                    var markup = Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                    window.UpdateLayout();
                    var zoom = view.Zoom();
                    var bounds = markup.Bounds;
                    Assert.Equal(Visibility.Visible, bar.Visibility);
                    Assert.True(bar.ActualHeight > 0);

                    void AssertFixed()
                    {
                        window.UpdateLayout();
                        Assert.Equal(Visibility.Visible, bar.Visibility);
                        Assert.True(bar.ActualHeight > 0);
                        Assert.Equal(zoom, view.Zoom());
                        AssertRect(bounds, markup.Bounds);
                    }

                    Assert.IsType<Button>(window.FindName("NavSelectButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    AssertFixed();
                    var center = new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
                    view.Press(ViewPoint(view, center), 1);
                    view.Release(ViewPoint(view, center));
                    Assert.Same(markup, session.Pages[1].Selected);
                    AssertFixed();

                    RaiseEscape(window);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    Assert.Null(session.Pages[1].Selected);
                    AssertFixed();

                    Assert.IsType<Button>(window.FindName("HighlightButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar")).Visibility == Visibility.Visible);
                    AssertFixed();

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar")).Visibility == Visibility.Visible);
                    AssertFixed();

                    Assert.IsType<Button>(window.FindName("CalloutButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar")).Visibility == Visibility.Visible);
                    AssertFixed();

                    HostStampLibrary.Open(settings).Add("Mark", HostStampPng());
                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed
                        && Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar")).Visibility == Visibility.Collapsed);
                    AssertFixed();

                    Assert.IsType<Button>(window.FindName("PanButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    AssertFixed();

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    AssertFixed();
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_bottom_bar_uses_navigation_icons()
    {
        var path = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(path), new WindowPlacement(), HostStampLibrary.Open(path));
                try
                {
                    var size = Assert.IsType<double>(window.FindResource("App.NavIconSize"));
                    var controlHeight = Assert.IsType<double>(window.FindResource("App.NavControlHeight"));
                    var margin = Assert.IsType<Thickness>(window.FindResource("App.ItemMargin"));
                    var layout = Assert.IsType<StackPanel>(window.FindName("LayoutGroup"));
                    var navigation = Assert.IsType<StackPanel>(window.FindName("NavigationGroup"));
                    var bar = Assert.IsType<Border>(window.FindName("NavigationBar"));
                    Assert.Equal(22d, size);
                    Assert.Equal(22d, controlHeight);
                    Assert.Equal(Orientation.Horizontal, layout.Orientation);
                    Assert.Equal(Orientation.Horizontal, navigation.Orientation);
                    Assert.Equal(HorizontalAlignment.Left, layout.HorizontalAlignment);
                    Assert.Equal(HorizontalAlignment.Center, navigation.HorizontalAlignment);
                    var grid = Assert.IsType<Grid>(layout.Parent);
                    Assert.Same(grid, navigation.Parent);
                    Assert.Same(grid, bar.Child);
                    Assert.Equal(2, grid.Children.Count);
                    Assert.Equal(3, grid.ColumnDefinitions.Count);
                    Assert.Equal(0, Grid.GetColumn(layout));
                    Assert.Equal(1, Grid.GetColumn(navigation));
                    Assert.Equal(new GridLength(1, GridUnitType.Star), grid.ColumnDefinitions[0].Width);
                    Assert.Equal(GridLength.Auto, grid.ColumnDefinitions[1].Width);
                    Assert.Equal(new GridLength(1, GridUnitType.Star), grid.ColumnDefinitions[2].Width);
                    AssertNoRectangles(bar);
                    Assert.Equal(5, layout.Children.Count);
                    AssertIcons(
                        layout.Children,
                        size,
                        margin,
                        ("UnsplitButton", "unsplit.png", false),
                        ("SplitVerticalButton", "split-vertical.png", false),
                        ("SplitHorizontalButton", "split-horizontal.png", false),
                        ("OneFullPageButton", "one-full-page.png", false),
                        ("ScrollingPagesButton", "scrolling-pages.png", false));
                    Assert.Equal(12, navigation.Children.Count);
                    AssertIcons(
                        navigation.Children,
                        size,
                        margin,
                        ("PanButton", "pan.png", true),
                        ("NavSelectButton", "select.png", true),
                        ("SelectTextButton", "select-text.png", false),
                        ("ZoomToolButton", "zoom.png", false),
                        ("FirstPageButton", "first-page.png", false),
                        ("PreviousPageButton", "previous-page.png", false));
                    var field = Assert.IsType<TextBox>(navigation.Children[6]);
                    Assert.Equal("PageField", field.Name);
                    Assert.False(field.IsReadOnly);
                    Assert.Equal("PageLabel", Assert.IsType<TextBlock>(navigation.Children[7]).Name);
                    AssertIcon(navigation.Children[8], "NextPageButton", "next-page.png", false, size, margin);
                    AssertIcon(navigation.Children[9], "LastPageButton", "last-page.png", false, size, margin);
                    AssertIcon(navigation.Children[10], "PreviousViewButton", "previous-view.png", false, size, margin);
                    AssertIcon(navigation.Children[11], "NextViewButton", "next-view.png", false, size, margin);
                    Assert.Equal(controlHeight, field.Height);
                    window.Show();
                    ViewerTestHost.Until(() => field.ActualHeight > 0);
                    Assert.Equal(controlHeight, field.ActualHeight);
                    AssertNavControlHeight(layout, controlHeight);
                    AssertNavControlHeight(navigation, controlHeight);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(path);
        }
    }

    [Fact]
    public void Surface_host_moves_between_pages_and_saves()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    var previous = Assert.IsType<Button>(window.FindName("PreviousPageButton"));
                    var next = Assert.IsType<Button>(window.FindName("NextPageButton"));
                    var save = Assert.IsType<MenuItem>(window.FindName("SaveButton"));
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    Assert.IsType<Image>(previous.Content);
                    Assert.IsType<Image>(next.Content);
                    Assert.Equal("Save", save.Header);
                    Assert.False(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                    Assert.False(save.IsEnabled);
                    Assert.Equal(string.Empty, field.Text);
                    Assert.Equal(string.Empty, label.Text);
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.False(previous.IsEnabled);
                    Assert.True(next.IsEnabled);
                    next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    Assert.True(previous.IsEnabled);
                    Assert.False(next.IsEnabled);
                    var source = PresentationSource.FromVisual(window);
                    Assert.NotNull(source);
                    var up = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.PageUp)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent
                    };
                    window.RaiseEvent(up);
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    save.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    Assert.True(save.IsEnabled);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Stepping_to_the_previous_or_next_page_exits_to_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var lineButton = Assert.IsType<Button>(window.FindName("LineButton"));
                    var textButton = Assert.IsType<Button>(window.FindName("TextButton"));
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var idleTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ToolBackground"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var line = Assert.IsType<LineMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Same(line, session.Pages[1].Selected);

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", field.Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, idleTool) && stroke.Visibility == Visibility.Collapsed);

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    RaiseKey(window, Key.PageUp);
                    Assert.Equal("1", field.Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, idleTool) && stroke.Visibility == Visibility.Collapsed);

                    textButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible && ReferenceEquals(textButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(120, 110)));
                    view.Release(ViewPoint(view, new Point(220, 160)));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Keep";
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", field.Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.False(session.Page(1).IsEditing);
                    var kept = Assert.IsType<TextBoxMarkup>(Assert.Single(session.Page(1).Layer.Items, item => item is TextBoxMarkup));
                    Assert.Equal("Keep", kept.Text);
                    Assert.Null(session.Page(1).Selected);
                    ViewerTestHost.Until(() => ReferenceEquals(textButton.Background, idleTool) && textBoxBar.Visibility == Visibility.Collapsed);

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", field.Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, idleTool) && stroke.Visibility == Visibility.Collapsed);

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    RaiseKey(window, Key.PageDown);
                    Assert.Equal("2", field.Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, idleTool) && stroke.Visibility == Visibility.Collapsed);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_loads_the_sample_through_the_session()
    {
        var settings = TempFiles.NewPath();
        try
        {
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    var save = Assert.IsType<MenuItem>(window.FindName("SaveButton"));
                    Assert.Equal(string.Empty, field.Text);
                    Assert.Equal(string.Empty, label.Text);
                    Assert.False(save.IsEnabled);
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.LoadSampleAsync();
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 2", label.Text);
                    Assert.False(Assert.IsType<Button>(window.FindName("PreviousPageButton")).IsEnabled);
                    Assert.True(Assert.IsType<Button>(window.FindName("NextPageButton")).IsEnabled);
                    Assert.True(save.IsEnabled);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0 && session.Pages[1].IsRendered);
                    using var vector = new VectorPage();
                    vector.Open(Path.Combine(AppContext.BaseDirectory, "sample.pdf"));
                    Assert.True(vector.TryPage(1, out _, out var size));
                    var zoom = view.Zoom();
                    var fittedWidth = zoom * size.Width;
                    var fittedHeight = zoom * size.Height;
                    Assert.True(fittedWidth <= view.RenderSize.Width + 1);
                    Assert.True(fittedHeight <= view.RenderSize.Height + 1);
                    Assert.True(Math.Abs(fittedWidth - view.RenderSize.Width) < 1.5
                        || Math.Abs(fittedHeight - view.RenderSize.Height) < 1.5);
                    var camera = view.Camera();
                    Assert.Equal((view.RenderSize.Width - fittedWidth) / 2, camera.PanX, 3);
                    Assert.Equal((view.RenderSize.Height - fittedHeight) / 2, camera.PanY, 3);
                    var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    Assert.True(ReferenceEquals(select.Background, activeTool));
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
        }
    }

    [Fact]
    public void Surface_host_changes_page_from_the_thumbnail_list_and_the_bottom_bar()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .AddBookmark("Notes", 1)
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    Assert.Equal(3, list.Items.Count);
                    Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Number);
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 3", label.Text);
                    Assert.Equal(Visibility.Collapsed, stroke.Visibility);
                    list.SelectedIndex = 2;
                    Assert.Equal("3", field.Text);
                    Assert.Equal("/ 3", label.Text);
                    var tree = Assert.IsType<TreeView>(window.FindName("BookmarkTree"));
                    var bookmark = Assert.IsType<TreeViewItem>(Assert.Single(tree.Items));
                    Assert.Equal("Notes", bookmark.Header);
                    bookmark.IsSelected = true;
                    Assert.Equal("2", field.Text);
                    var last = Assert.IsType<Button>(window.FindName("LastPageButton"));
                    var first = Assert.IsType<Button>(window.FindName("FirstPageButton"));
                    last.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("3", field.Text);
                    Assert.False(last.IsEnabled);
                    first.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", field.Text);
                    Assert.False(first.IsEnabled);
                    field.Text = "2";
                    field.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    Assert.Equal("2", field.Text);
                    Assert.Equal("/ 3", label.Text);
                    HostStampLibrary.Open(settings).Add("Mark", HostStampPng());
                    ChooseStamp(window, "Mark");
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    Assert.Equal(Visibility.Visible, Assert.IsType<Border>(window.FindName("PropertiesBar")).Visibility);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.Equal(Visibility.Visible, Assert.IsType<Border>(window.FindName("PropertiesBar")).Visibility);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Opening_a_large_pdf_leaves_the_dispatcher_responsive()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 300; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    var pulsed = false;
                    window.Dispatcher.BeginInvoke(() => pulsed = true);
                    ViewerTestHost.Until(() => pulsed, 10000);
                    Assert.True(pulsed);
                    ViewerTestHost.Until(() => opening.IsCompleted, 20000);
                    opening.GetAwaiter().GetResult();
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    Assert.Equal("/ 300", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Opening_a_large_pdf_shows_page_one_and_thumbnail_placeholders()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 300; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 20000);
                    opening.GetAwaiter().GetResult();
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var label = Assert.IsType<TextBlock>(window.FindName("PageLabel"));
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.Equal("1", field.Text);
                    Assert.Equal("/ 300", label.Text);
                    Assert.Equal(300, list.Items.Count);
                    Assert.Equal(1, Assert.IsType<PageThumbnail>(list.Items[0]).Number);
                    Assert.Equal(300, Assert.IsType<PageThumbnail>(list.Items[299]).Number);
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    Assert.Single(session.Pages);
                    Assert.True(session.Pages.ContainsKey(1));
                    Assert.False(session.Pages.ContainsKey(2));
                    Assert.False(session.Pages.ContainsKey(300));
                    Assert.Equal(0, session.FragmentReads);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem, 10000);
                    Assert.Single(session.Pages);
                    Assert.False(session.Pages.ContainsKey(2));
                    var rowHeight = (double)window.FindResource("App.PageRowHeight");
                    var firstRow = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                    Assert.Equal(rowHeight, firstRow.Height);
                    Assert.Equal(rowHeight, firstRow.ActualHeight);
                    Assert.Equal(1, Assert.IsType<PageThumbnail>(firstRow.Content).Number);
                    Assert.IsType<StackPanel>(FindThumbRoot(firstRow));
                    list.ScrollIntoView(list.Items[299]);
                    list.UpdateLayout();
                    ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(299) is ListBoxItem, 10000);
                    var lastRow = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(299));
                    Assert.Equal(300, Assert.IsType<PageThumbnail>(lastRow.Content).Number);
                    Assert.IsType<StackPanel>(FindThumbRoot(lastRow));
                    Assert.Equal("1", field.Text);
                    Assert.Single(session.Pages);
                    Assert.True(session.Pages.ContainsKey(1));
                    Assert.False(session.Pages.ContainsKey(2));
                    Assert.False(session.Pages.ContainsKey(300));
                    Assert.Equal(0, session.FragmentReads);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => field.Text == "2");
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.True(session.Pages.ContainsKey(2));
                    Assert.True(session.Pages[2].IsRendered);
                    Assert.False(session.Pages.ContainsKey(3));
                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => field.Text == "1");
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => field.Text == "2" && session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.True(session.Pages[2].IsRendered);
                    Assert.NotEmpty(session.Pages[2].Content.Children);
                    Assert.Equal(0, session.FragmentReads);
                    Assert.IsType<Button>(window.FindName("SelectTextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => session.FragmentReads > 0);
                    Assert.True(session.FragmentReads > 0);
                    var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => TryPaneScroll(pane) is ScrollViewer found && found.Visibility == Visibility.Visible, 30000);
                    var scroll = PaneScroll(pane);
                    Assert.Equal(Visibility.Collapsed, view.Visibility);
                    Assert.Equal(Visibility.Visible, scroll.Visibility);
                    Assert.IsType<ItemsControl>(scroll.Content);
                    Assert.IsType<VirtualizingStackPanel>(FindPanel(scroll));
                    Assert.Equal("2", field.Text);
                    Assert.False(session.Pages.ContainsKey(300));
                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible, 10000);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Pages_panel_shows_a_placeholder_then_swaps_in_the_snapshot()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            var builder = PdfDocumentBuilder.Create();
            for (var page = 1; page <= 40; page++)
            {
                builder.AddPage(content => content.AddText(page.ToString(), 72, 520, "Helvetica", 12));
            }

            builder.Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    ViewerTestHost.Until(() => list.Items.Count == 40 && list.ItemContainerGenerator.ContainerFromIndex(39) is ListBoxItem, 10000);
                    var last = Assert.IsType<PageThumbnail>(list.Items[39]);
                    Assert.Equal(40, last.Number);
                    list.ScrollIntoView(list.Items[39]);
                    list.UpdateLayout();
                    var lastRow = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(39));
                    var lastRoot = Assert.IsType<StackPanel>(FindThumbRoot(lastRow));
                    if (!last.HasImage)
                    {
                        var placeholder = Assert.IsType<Border>(FindPlaceholder(lastRoot));
                        Assert.Equal(Visibility.Visible, placeholder.Visibility);
                        Assert.Equal("40", Assert.IsType<TextBlock>(placeholder.Child).Text);
                    }

                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var first = Assert.IsType<PageThumbnail>(list.Items[0]);
                    ViewerTestHost.Until(() => first.HasImage, 10000);
                    list.ScrollIntoView(list.Items[0]);
                    list.UpdateLayout();
                    ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(0) is ListBoxItem, 10000);
                    var firstRow = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(0));
                    var firstRoot = Assert.IsType<StackPanel>(FindThumbRoot(firstRow));
                    var image = Assert.IsType<Image>(FindThumbImage(firstRoot));
                    Assert.Equal(Visibility.Visible, image.Visibility);
                    var firstShown = Assert.IsAssignableFrom<BitmapSource>(image.Source);
                    Assert.Equal(first.Image!.PixelWidth, firstShown.PixelWidth);
                    Assert.Equal(first.Image.PixelHeight, firstShown.PixelHeight);
                    Assert.Equal(Visibility.Collapsed, Assert.IsType<Border>(FindPlaceholder(firstRoot)).Visibility);
                    ViewerTestHost.Until(() => last.HasImage, 20000);
                    list.ScrollIntoView(list.Items[39]);
                    list.UpdateLayout();
                    ViewerTestHost.Until(() => list.ItemContainerGenerator.ContainerFromIndex(39) is ListBoxItem, 10000);
                    lastRow = Assert.IsType<ListBoxItem>(list.ItemContainerGenerator.ContainerFromIndex(39));
                    lastRoot = Assert.IsType<StackPanel>(FindThumbRoot(lastRow));
                    var lastShown = Assert.IsAssignableFrom<BitmapSource>(Assert.IsType<Image>(FindThumbImage(lastRoot)).Source);
                    Assert.Equal(last.Image!.PixelWidth, lastShown.PixelWidth);
                    Assert.Equal(last.Image.PixelHeight, lastShown.PixelHeight);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Pages_panel_keeps_the_snapshot_after_a_later_markup()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    var thumb = Assert.IsType<PageThumbnail>(list.Items[0]);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered && thumb.HasImage, 10000);
                    var snapshot = thumb.Image;
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(90, 100)));
                    view.Release(ViewPoint(view, new Point(140, 180)));
                    Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Same(snapshot, thumb.Image);
                    Assert.True(session.Thumbnails.TryGet(1, out var stored));
                    Assert.Same(snapshot, stored);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Opening_another_document_adds_a_tab_and_shows_the_new_thumbnail_list()
    {
        var settings = TempFiles.NewPath();
        var first = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var second = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("One", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Two", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("Three", 72, 520, "Helvetica", 12))
                .Save(first);
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Next", 72, 520, "Helvetica", 12))
                .Save(second);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(first);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var list = Assert.IsType<ListBox>(window.FindName("PageList"));
                    Assert.Equal(3, list.Items.Count);
                    ViewerTestHost.Until(() => Assert.IsType<PageThumbnail>(list.Items[0]).HasImage, 10000);
                    var firstSession = Assert.IsType<DocumentSession>(window.Session);
                    var again = window.OpenDocumentAsync(second);
                    ViewerTestHost.Until(() => again.IsCompleted, 10000);
                    again.GetAwaiter().GetResult();
                    Assert.Single(list.Items);
                    var thumb = Assert.IsType<PageThumbnail>(list.Items[0]);
                    Assert.Equal(1, thumb.Number);
                    ViewerTestHost.Until(() => thumb.HasImage, 10000);
                    Assert.Equal("/ 1", Assert.IsType<TextBlock>(window.FindName("PageLabel")).Text);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                    Assert.NotSame(firstSession, window.Session);
                    Assert.Equal(3, firstSession.PageCount);
                    var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    var tabs = Assert.Single(pane.Children.OfType<TabControl>());
                    Assert.Equal(2, tabs.Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(first))
            {
                File.Delete(first);
            }

            if (File.Exists(second))
            {
                File.Delete(second);
            }
        }
    }

    [Fact]
    public void One_full_page_fits_the_page_in_the_view()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var fit = Assert.IsType<Button>(window.FindName("OneFullPageButton"));
                    Assert.True(fit.IsEnabled);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0);
                    view.ZoomIn();
                    view.SetHand(true);
                    view.Press(new Point(8, 6), 1);
                    view.Move(new Point(28, 26));
                    view.Release(new Point(28, 26));
                    fit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    using var vector = new VectorPage();
                    vector.Open(path);
                    Assert.True(vector.TryPage(1, out _, out var size));
                    var zoom = view.Zoom();
                    var fittedWidth = zoom * size.Width;
                    var fittedHeight = zoom * size.Height;
                    Assert.True(fittedWidth <= view.RenderSize.Width + 1);
                    Assert.True(fittedHeight <= view.RenderSize.Height + 1);
                    Assert.True(Math.Abs(fittedWidth - view.RenderSize.Width) < 1.5
                        || Math.Abs(fittedHeight - view.RenderSize.Height) < 1.5);
                    var camera = view.Camera();
                    Assert.Equal((view.RenderSize.Width - fittedWidth) / 2, camera.PanX, 3);
                    Assert.Equal((view.RenderSize.Height - fittedHeight) / 2, camera.PanY, 3);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Page_is_white_to_the_edge_and_the_surrounding_panel_keeps_the_theme_background()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0);
                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.UpdateLayout();

                    var panel = Assert.IsType<Border>(VisualTreeHelper.GetParent(Assert.IsType<Grid>(window.FindName("DocumentGrid"))));
                    var theme = Assert.IsType<SolidColorBrush>(window.FindResource("App.DocumentBackground"));
                    var panelBrush = Assert.IsType<SolidColorBrush>(panel.Background);
                    Assert.Equal(theme.Color, panelBrush.Color);

                    using var vector = new VectorPage();
                    vector.Open(path);
                    Assert.True(vector.TryPage(1, out _, out var size));
                    var camera = view.Camera();
                    var page = new Rect(camera.PanX, camera.PanY, size.Width * camera.Zoom, size.Height * camera.Zoom);
                    var width = Math.Max(1, (int)Math.Ceiling(window.ActualWidth));
                    var height = Math.Max(1, (int)Math.Ceiling(window.ActualHeight));
                    var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(window);

                    AssertHostPixel(bitmap, view, window, page.Left + 2, page.Top + 2, Colors.White);
                    AssertHostPixel(bitmap, view, window, page.Right - 3, page.Top + 2, Colors.White);
                    AssertHostPixel(bitmap, view, window, page.Left + 2, page.Bottom - 3, Colors.White);
                    AssertHostPixel(bitmap, view, window, page.Right - 3, page.Bottom - 3, Colors.White);

                    var surround = page.Left > 8
                        ? new Point(page.Left / 2, view.RenderSize.Height / 2)
                        : new Point(view.RenderSize.Width / 2, page.Top / 2);
                    Assert.True(surround.X >= 0 && surround.Y >= 0);
                    Assert.False(page.Contains(surround));
                    AssertHostPixel(bitmap, view, window, surround.X, surround.Y, theme.Color);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Zoom_controls_change_scale_without_replacing_the_page_drawing()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && view.RenderSize.Height > 0);
                    var drawing = session.Pages[1].Content.Children[0];
                    Assert.Null(view.ContentCache());
                    var start = view.Zoom();

                    Menu(window, "Zoom in").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.True(view.Zoom() > start);
                    Assert.Equal(view.Zoom(), session.Pages[1].Transform.Value.M11);
                    Assert.Null(view.ContentCache());
                    Assert.Same(drawing, session.Pages[1].Content.Children[0]);

                    Menu(window, "Zoom out").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Equal(start, view.Zoom());
                    Assert.Null(view.ContentCache());
                    Assert.Same(drawing, session.Pages[1].Content.Children[0]);

                    var wheel = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, 120)
                    {
                        RoutedEvent = UIElement.PreviewMouseWheelEvent
                    };
                    view.RaiseEvent(wheel);
                    Assert.True(view.Zoom() > start);
                    Assert.Equal(view.Zoom(), session.Pages[1].Transform.Value.M11);
                    Assert.Null(view.ContentCache());
                    Assert.Same(drawing, session.Pages[1].Content.Children[0]);

                    Menu(window, "Fit width").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    var width = session.PageSize(1).Width;
                    Assert.True(width > 0);
                    Assert.Equal(view.RenderSize.Width, width * view.Zoom(), 3);
                    Assert.Equal(view.Zoom(), session.Pages[1].Transform.Value.M11);
                    Assert.Null(view.ContentCache());
                    Assert.Same(drawing, session.Pages[1].Content.Children[0]);
                    Assert.Single(session.Pages);
                    Assert.Equal(0, session.FragmentReads);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Previous_and_next_view_restore_page_zoom_and_pan()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var previous = Assert.IsType<Button>(window.FindName("PreviousViewButton"));
                    var next = Assert.IsType<Button>(window.FindName("NextViewButton"));
                    Assert.True(previous.IsEnabled);
                    Assert.True(next.IsEnabled);
                    view.ZoomIn();
                    view.SetHand(true);
                    view.Press(new Point(8, 6), 1);
                    view.Move(new Point(28, 26));
                    view.Release(new Point(28, 26));
                    var camera = view.Camera();
                    Assert.NotEqual(1, camera.Zoom);
                    Assert.NotEqual(0, camera.PanX);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", field.Text);
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && Math.Abs(view.Center().X - session.PageSize(2).Width / 2) < 1);
                    previous.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", field.Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered && Math.Abs(view.Zoom() - camera.Zoom) < 0.001);
                    var restored = view.Camera();
                    Assert.Equal(camera.Zoom, restored.Zoom);
                    Assert.Equal(camera.PanX, restored.PanX);
                    Assert.Equal(camera.PanY, restored.PanY);
                    next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", field.Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Split_opens_a_second_pane_and_unsplit_removes_it()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));
                    var vertical = Assert.IsType<Button>(window.FindName("SplitVerticalButton"));
                    var horizontal = Assert.IsType<Button>(window.FindName("SplitHorizontalButton"));
                    var unsplit = Assert.IsType<Button>(window.FindName("UnsplitButton"));
                    Assert.True(vertical.IsEnabled);
                    Assert.True(horizontal.IsEnabled);
                    Assert.False(unsplit.IsEnabled);
                    Assert.Single(grid.Children);
                    vertical.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.True(unsplit.IsEnabled);
                    Assert.Equal(3, grid.Children.Count);
                    Assert.Equal(3, grid.ColumnDefinitions.Count);
                    var second = Assert.IsType<Grid>(grid.Children[1]);
                    ViewerTestHost.PaneView(second);
                    horizontal.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(3, grid.RowDefinitions.Count);
                    Assert.Empty(grid.ColumnDefinitions);
                    unsplit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Single(grid.Children);
                    Assert.Empty(grid.RowDefinitions);
                    Assert.Empty(grid.ColumnDefinitions);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Scrolling_pages_control_toggles_continuous_vertical_scroll()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var pane = Assert.IsType<Grid>(window.FindName("PrimaryPane"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    Assert.Null(TryPaneScroll(pane));
                    Assert.IsType<Button>(window.FindName("ScrollingPagesButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => TryPaneScroll(pane) is ScrollViewer found && found.Visibility == Visibility.Visible && view.Visibility == Visibility.Collapsed, 10000);
                    var scroll = PaneScroll(pane);
                    var pages = Assert.IsType<ItemsControl>(scroll.Content);
                    Assert.Equal(2, pages.Items.Count);
                    var panel = Assert.IsType<VirtualizingStackPanel>(FindPanel(scroll));
                    Assert.Equal(Orientation.Vertical, panel.Orientation);
                    var gap = (double)window.FindResource("App.PageGap");
                    ViewerTestHost.Until(() => pages.ItemContainerGenerator.ContainerFromIndex(0) is not null, 10000);
                    var first = Assert.IsAssignableFrom<FrameworkElement>(pages.ItemContainerGenerator.ContainerFromIndex(0));
                    window.UpdateLayout();
                    Assert.True(first.ActualHeight > gap);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => field.Text == "2" && scroll.VerticalOffset > 0, 10000);
                    Assert.True(scroll.VerticalOffset > 0);
                    Assert.IsType<Button>(window.FindName("FirstPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => field.Text == "1" && scroll.VerticalOffset < 1, 10000);
                    Assert.IsType<Button>(window.FindName("OneFullPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => view.Visibility == Visibility.Visible && TryPaneScroll(pane) is null, 10000);
                    Assert.Equal("1", field.Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(1) && session.Pages[1].IsRendered);
                    Assert.True(session.Pages[1].IsRendered);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Surface_host_has_no_render_mode_or_dpi_control()
    {
        var settings = TempFiles.NewPath();
        var letter = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var heavy = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(letter);
            SaveHeavy(heavy, 700000);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    Assert.Null(window.FindName("RenderModeBar"));
                    Assert.Null(window.FindName("RenderModeButton"));
                    Assert.Null(window.FindName("BitmapDpiSpinner"));
                    Assert.Null(window.FindName("BitmapDpiBox"));
                    Assert.Null(window.FindName("CadScaleSpinner"));

                    var opening = window.OpenDocumentAsync(letter);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    Assert.False(session.Pages[1].IsBitmap);
                    Assert.IsType<DrawingGroup>(session.Pages[1].Content.Children[0]);
                    var letterDrawing = session.Pages[1].Content.Children[0];
                    Menu(window, "Zoom in").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Same(letterDrawing, session.Pages[1].Content.Children[0]);
                    Assert.Null(view.ContentCache());

                    var heavyOpen = window.OpenDocumentAsync(heavy);
                    ViewerTestHost.Until(() => heavyOpen.IsCompleted, 20000);
                    heavyOpen.GetAwaiter().GetResult();
                    session = Assert.IsType<DocumentSession>(window.Session);
                    Assert.True(session.Pages[1].IsBitmap);
                    Assert.Equal(BitmapDpi.Default, session.Pages[1].Dpi);
                    Assert.IsType<ImageDrawing>(session.Pages[1].Content.Children[0]);
                    Assert.DoesNotContain(session.Pages[1].Content.Children, child => child is DrawingGroup);
                    var shown = session.Pages[1].Content.Children[0];
                    Menu(window, "Zoom in").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                    Assert.Same(shown, session.Pages[1].Content.Children[0]);
                    Assert.Null(view.ContentCache());
                    Assert.Equal(0, session.FragmentReads);
                    Assert.Equal(string.Empty, Assert.IsType<TextBlock>(window.FindName("Fault")).Text);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(letter))
            {
                File.Delete(letter);
            }

            if (File.Exists(heavy))
            {
                File.Delete(heavy);
            }
        }
    }

    [Fact]
    public void Exit_paths_cancel_the_active_tool_and_return_to_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Empty(session.Markup.Items);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Empty(session.Markup.Items);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(90, 100)));
                    view.Release(ViewPoint(view, new Point(140, 160)));
                    var committed = Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Same(committed, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(200, 40)), 1);
                    view.Release(ViewPoint(view, new Point(200, 40)));
                    Assert.True(session.Pages[1].Pending);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.False(session.Pages[2].Pending);
                    Assert.Null(session.Pages[2].Selected);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Move(ViewPoint(view, new Point(120, 100)));
                    view.Release(ViewPoint(view, new Point(140, 160)));
                    Assert.Single(session.Markup.Items);

                    Assert.IsType<Button>(window.FindName("TextButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var textBoxBar = Assert.IsType<TextBoxPropertyBar>(window.FindName("TextBoxPropertyBar"));
                    var fontSize = TextBoxFontSize(textBoxBar);
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Visible
                        && fontSize.Text == InvariantNumber.Text(12));
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(90, 90)));
                    Assert.NotEmpty(session.Pages[2].Overlay.Children);
                    view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    {
                        RoutedEvent = Mouse.LostMouseCaptureEvent
                    });
                    ViewerTestHost.Until(() => textBoxBar.Visibility == Visibility.Collapsed);
                    Assert.Single(session.Markup.Items);
                    Assert.Empty(session.Pages[2].Overlay.Children);
                    Assert.Null(session.Pages[2].Selected);
                    Assert.False(session.Pages[2].IsEditing);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(120, 120)));
                    view.Release(ViewPoint(view, new Point(180, 160)));
                    Assert.Single(session.Markup.Items);
                    Assert.False(session.Pages[2].IsEditing);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Exit_paths_cancel_an_active_handle_drag()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var lineButton = Assert.IsType<Button>(window.FindName("LineButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var line = Assert.IsType<LineMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    var start = line.Start;
                    var end = line.End;

                    var escaped = start + new Vector(24, 16);
                    view.Press(ViewPoint(view, start), 1);
                    view.Move(ViewPoint(view, escaped));
                    AssertPoint(escaped, line.Start);
                    AssertPoint(end, line.End);
                    RaiseEscape(window);
                    view.Move(ViewPoint(view, escaped + new Vector(18, 12)));
                    session.Pages[1].PointerMove(escaped + new Vector(18, 12));
                    AssertPoint(escaped, line.Start);
                    AssertPoint(end, line.End);
                    view.Release(ViewPoint(view, escaped));

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    var switched = escaped + new Vector(12, 8);
                    view.Press(ViewPoint(view, escaped), 1);
                    view.Move(ViewPoint(view, switched));
                    AssertPoint(switched, line.Start);
                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    view.Move(ViewPoint(view, switched + new Vector(10, 10)));
                    session.Pages[1].PointerMove(switched + new Vector(10, 10));
                    AssertPoint(switched, line.Start);
                    AssertPoint(end, line.End);
                    view.Release(ViewPoint(view, switched));

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    var paged = switched + new Vector(8, 14);
                    view.Press(ViewPoint(view, switched), 1);
                    view.Move(ViewPoint(view, paged));
                    AssertPoint(paged, line.Start);
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    session.Page(1).PointerMove(paged + new Vector(16, 10));
                    AssertPoint(paged, line.Start);
                    AssertPoint(end, line.End);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    var field = Assert.IsType<TextBox>(window.FindName("PageField"));
                    var controlled = paged + new Vector(10, 6);
                    view.Press(ViewPoint(view, paged), 1);
                    view.Move(ViewPoint(view, controlled));
                    AssertPoint(controlled, line.Start);
                    field.Text = "2";
                    field.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    Assert.Equal("2", field.Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    session.Page(1).PointerMove(controlled + new Vector(14, 8));
                    AssertPoint(controlled, line.Start);
                    AssertPoint(end, line.End);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", field.Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    var lost = controlled + new Vector(6, 12);
                    view.Press(ViewPoint(view, controlled), 1);
                    view.Move(ViewPoint(view, lost));
                    AssertPoint(lost, line.Start);
                    view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    {
                        RoutedEvent = Mouse.LostMouseCaptureEvent
                    });
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    view.Move(ViewPoint(view, lost + new Vector(12, 12)));
                    session.Pages[1].PointerMove(lost + new Vector(12, 12));
                    AssertPoint(lost, line.Start);
                    AssertPoint(end, line.End);

                    view.Press(ViewPoint(view, lost), 1);
                    var completed = lost + new Vector(8, -4);
                    view.Move(ViewPoint(view, completed));
                    view.Release(ViewPoint(view, completed));
                    AssertPoint(completed, line.Start);
                    AssertPoint(end, line.End);
                    view.Move(ViewPoint(view, completed + new Vector(20, 20)));
                    session.Pages[1].PointerMove(completed + new Vector(20, 20));
                    AssertPoint(completed, line.Start);
                    AssertPoint(end, line.End);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Capture_lost_cancels_an_active_markup_move_and_callout_tip_drag()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var rectangleButton = Assert.IsType<Button>(window.FindName("RectangleButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    rectangleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangleButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 50)), 1);
                    view.Move(ViewPoint(view, new Point(90, 100)));
                    view.Release(ViewPoint(view, new Point(140, 180)));
                    var rectangle = Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                    var origin = new Point(90, 110);
                    var moved = origin + new Vector(30, 20);
                    var originalBounds = rectangle.Bounds;
                    view.Press(ViewPoint(view, origin), 1);
                    view.Move(ViewPoint(view, moved));
                    AssertRect(Rect.Offset(originalBounds, new Vector(30, 20)), rectangle.Bounds);
                    view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    {
                        RoutedEvent = Mouse.LostMouseCaptureEvent
                    });
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    var heldBounds = rectangle.Bounds;
                    view.Move(ViewPoint(view, moved + new Vector(18, 12)));
                    session.Pages[1].PointerMove(moved + new Vector(18, 12));
                    AssertRect(heldBounds, rectangle.Bounds);
                    Assert.Empty(session.Pages[1].Overlay.Children);

                    view.Press(ViewPoint(view, moved), 1);
                    var completed = moved + new Vector(8, -6);
                    view.Move(ViewPoint(view, completed));
                    view.Release(ViewPoint(view, completed));
                    AssertRect(Rect.Offset(heldBounds, new Vector(8, -6)), rectangle.Bounds);
                    view.Move(ViewPoint(view, completed + new Vector(20, 20)));
                    session.Pages[1].PointerMove(completed + new Vector(20, 20));
                    AssertRect(Rect.Offset(heldBounds, new Vector(8, -6)), rectangle.Bounds);

                    var calloutProperties = Assert.IsType<CalloutPropertyBar>(window.FindName("CalloutPropertyBar"));
                    var calloutButton = Assert.IsType<Button>(window.FindName("CalloutButton"));
                    calloutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Visible
                        && ReferenceEquals(calloutButton.Background, activeTool));
                    var tip = new Point(40, 280);
                    var boxOrigin = new Point(180, 220);
                    view.Press(ViewPoint(view, tip), 1);
                    view.Release(ViewPoint(view, tip));
                    view.Press(ViewPoint(view, boxOrigin), 1);
                    view.Release(ViewPoint(view, boxOrigin));
                    ViewerTestHost.Until(() => session.Pages[1].IsEditing);
                    FindTypewriterEditor(window).Text = "Note";
                    view.Press(ViewPoint(view, new Point(320, 80)), 1);
                    ViewerTestHost.Until(() => !session.Pages[1].IsEditing);
                    var callout = Assert.IsType<PdfViewer.Surface.CalloutMarkup>(session.Markup.Items[1]);
                    Assert.Equal("Note", callout.Text);
                    var startTip = callout.LeaderTip(0);
                    var startBox = callout.Box;
                    var draggedTip = startTip + new Vector(14, -9);
                    view.Press(ViewPoint(view, startTip), 1);
                    view.Move(ViewPoint(view, draggedTip));
                    AssertPoint(draggedTip, callout.LeaderTip(0));
                    AssertRect(startBox, callout.Box);
                    view.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    {
                        RoutedEvent = Mouse.LostMouseCaptureEvent
                    });
                    ViewerTestHost.Until(() => calloutProperties.Visibility == Visibility.Collapsed);
                    var heldTip = callout.LeaderTip(0);
                    view.Move(ViewPoint(view, draggedTip + new Vector(12, 8)));
                    session.Pages[1].PointerMove(draggedTip + new Vector(12, 8));
                    AssertPoint(heldTip, callout.LeaderTip(0));
                    AssertRect(startBox, callout.Box);
                    Assert.Empty(session.Pages[1].Overlay.Children);

                    view.Press(ViewPoint(view, heldTip), 1);
                    var completedTip = heldTip + new Vector(6, 4);
                    view.Move(ViewPoint(view, completedTip));
                    view.Release(ViewPoint(view, completedTip));
                    AssertPoint(completedTip, callout.LeaderTip(0));
                    AssertRect(startBox, callout.Box);
                    view.Move(ViewPoint(view, completedTip + new Vector(16, 10)));
                    session.Pages[1].PointerMove(completedTip + new Vector(16, 10));
                    AssertPoint(completedTip, callout.LeaderTip(0));
                    AssertRect(startBox, callout.Box);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Line_tool_commits_selects_and_returns_to_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var lineButton = Assert.IsType<Button>(window.FindName("LineButton"));

                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    var thickness = ShapeThickness(window);
                    thickness.Text = InvariantNumber.Text(6);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(settings, "Surface.Line.Thickness", InvariantNumber.Text(6)));

                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    view.Move(ViewPoint(view, new Point(90, 80)));
                    Assert.NotEmpty(session.Pages[1].Overlay.Children);
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var clicked = Assert.IsType<LineMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Equal(6, clicked.Thickness);
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    thickness.Text = InvariantNumber.Text(8);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => clicked.Thickness == 8);
                    Assert.Equal(8, clicked.Thickness);

                    view.Press(ViewPoint(view, clicked.Start), 1);
                    view.Release(ViewPoint(view, clicked.Start));
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);

                    view.Press(ViewPoint(view, new Point(8, 8)), 1);
                    view.Release(ViewPoint(view, new Point(8, 8)));
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(80, 240)));
                    view.Release(ViewPoint(view, new Point(120, 280)));
                    Assert.Single(session.Markup.Items);

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    Assert.Single(session.Markup.Items);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    view.Press(ViewPoint(view, new Point(180, 200)), 1);
                    view.Move(ViewPoint(view, new Point(220, 240)));
                    view.Release(ViewPoint(view, new Point(280, 300)));
                    var dragged = Assert.IsType<LineMarkup>(session.Markup.Items[1]);
                    Assert.Same(dragged, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    RaiseEscape(window);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    Assert.Equal(2, session.Markup.Items.Count);
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Move(ViewPoint(view, new Point(90, 360)));
                    view.Release(ViewPoint(view, new Point(140, 400)));
                    Assert.Equal(2, session.Markup.Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Line_commit_keeps_selection_until_page_change_or_tool_switch()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var lineButton = Assert.IsType<Button>(window.FindName("LineButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var committed = Assert.IsType<LineMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Same(committed, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.False(ReferenceEquals(lineButton.Background, activeTool));

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    Assert.Null(session.Pages[2].Selected);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(160, 280)), 1);
                    view.Release(ViewPoint(view, new Point(160, 280)));
                    var second = Assert.IsType<LineMarkup>(session.Pages[1].Layer.Items[1]);
                    Assert.Same(second, session.Pages[1].Selected);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Escape_cancels_a_pending_line_only_on_the_current_split_pane()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));

                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(3, grid.Children.Count);
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && second.RenderSize.Width > 0);

                    var lineButton = Assert.IsType<Button>(window.FindName("LineButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    lineButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(lineButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);

                    second.Press(ViewPoint(second, new Point(40, 40)), 1);
                    second.Release(ViewPoint(second, new Point(40, 40)));
                    Assert.True(session.Pages[2].Pending);
                    Activate(primary);
                    primary.Press(ViewPoint(primary, new Point(50, 50)), 1);
                    primary.Release(ViewPoint(primary, new Point(50, 50)));
                    Assert.True(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);

                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    Assert.NotEmpty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(lineButton.Background, activeTool));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    Activate(second);
                    RaiseEscape(window);
                    Assert.False(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(lineButton.Background, activeTool));
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.Empty(session.Pages[2].Layer.Items);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Arrow_tool_commits_selects_and_returns_to_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var arrowButton = Assert.IsType<Button>(window.FindName("ArrowButton"));

                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    arrowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(arrowButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    var thickness = ShapeThickness(window);
                    thickness.Text = InvariantNumber.Text(6);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(settings, "Surface.Arrow.Thickness", InvariantNumber.Text(6)));

                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    view.Move(ViewPoint(view, new Point(90, 80)));
                    Assert.NotEmpty(session.Pages[1].Overlay.Children);
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var clicked = Assert.IsType<ArrowMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Equal(6, clicked.Thickness);
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    thickness.Text = InvariantNumber.Text(8);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => clicked.Thickness == 8);
                    Assert.Equal(8, clicked.Thickness);

                    view.Press(ViewPoint(view, clicked.Start), 1);
                    view.Release(ViewPoint(view, clicked.Start));
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);

                    view.Press(ViewPoint(view, new Point(8, 8)), 1);
                    view.Release(ViewPoint(view, new Point(8, 8)));
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(80, 240)));
                    view.Release(ViewPoint(view, new Point(120, 280)));
                    Assert.Single(session.Markup.Items);

                    arrowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(arrowButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    Assert.Single(session.Markup.Items);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    view.Press(ViewPoint(view, new Point(180, 200)), 1);
                    view.Move(ViewPoint(view, new Point(220, 240)));
                    view.Release(ViewPoint(view, new Point(280, 300)));
                    var dragged = Assert.IsType<ArrowMarkup>(session.Markup.Items[1]);
                    Assert.Same(dragged, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    RaiseEscape(window);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    Assert.Equal(2, session.Markup.Items.Count);
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Move(ViewPoint(view, new Point(90, 360)));
                    view.Release(ViewPoint(view, new Point(140, 400)));
                    Assert.Equal(2, session.Markup.Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Arrow_commit_keeps_selection_until_page_change_or_tool_switch()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var arrowButton = Assert.IsType<Button>(window.FindName("ArrowButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    arrowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(arrowButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var committed = Assert.IsType<ArrowMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Same(committed, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.False(ReferenceEquals(arrowButton.Background, activeTool));

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    Assert.Null(session.Pages[2].Selected);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    arrowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(arrowButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(160, 280)), 1);
                    view.Release(ViewPoint(view, new Point(160, 280)));
                    var second = Assert.IsType<ArrowMarkup>(session.Pages[1].Layer.Items[1]);
                    Assert.Same(second, session.Pages[1].Selected);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Escape_cancels_a_pending_arrow_only_on_the_current_split_pane()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));

                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(3, grid.Children.Count);
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && second.RenderSize.Width > 0);

                    var arrowButton = Assert.IsType<Button>(window.FindName("ArrowButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    arrowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(arrowButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);

                    second.Press(ViewPoint(second, new Point(40, 40)), 1);
                    second.Release(ViewPoint(second, new Point(40, 40)));
                    Assert.True(session.Pages[2].Pending);
                    Activate(primary);
                    primary.Press(ViewPoint(primary, new Point(50, 50)), 1);
                    primary.Release(ViewPoint(primary, new Point(50, 50)));
                    Assert.True(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);

                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    Assert.NotEmpty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(arrowButton.Background, activeTool));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    Activate(second);
                    RaiseEscape(window);
                    Assert.False(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(arrowButton.Background, activeTool));
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.Empty(session.Pages[2].Layer.Items);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Rectangle_tool_commits_selects_and_returns_to_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var rectangleButton = Assert.IsType<Button>(window.FindName("RectangleButton"));

                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    rectangleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangleButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    var thickness = RectCloudThickness(window);
                    thickness.Text = InvariantNumber.Text(6);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(settings, "Surface.Rectangle.Thickness", InvariantNumber.Text(6)));

                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    Assert.True(session.Pages[1].Pending);
                    view.Move(ViewPoint(view, new Point(90, 80)));
                    Assert.NotEmpty(session.Pages[1].Overlay.Children);
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var clicked = Assert.IsType<RectangleMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Equal(6, clicked.Thickness);
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    thickness.Text = InvariantNumber.Text(8);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => clicked.Thickness == 8);
                    Assert.Equal(8, clicked.Thickness);

                    view.Press(ViewPoint(view, new Point(100, 90)), 1);
                    view.Release(ViewPoint(view, new Point(100, 90)));
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);

                    view.Press(ViewPoint(view, new Point(8, 8)), 1);
                    view.Release(ViewPoint(view, new Point(8, 8)));
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Move(ViewPoint(view, new Point(80, 240)));
                    view.Release(ViewPoint(view, new Point(120, 280)));
                    Assert.Single(session.Markup.Items);

                    rectangleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangleButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    Assert.Single(session.Markup.Items);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    view.Press(ViewPoint(view, new Point(180, 200)), 1);
                    view.Move(ViewPoint(view, new Point(220, 240)));
                    view.Release(ViewPoint(view, new Point(280, 300)));
                    var dragged = Assert.IsType<RectangleMarkup>(session.Markup.Items[1]);
                    Assert.Same(dragged, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    RaiseEscape(window);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    Assert.Equal(2, session.Markup.Items.Count);
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Move(ViewPoint(view, new Point(90, 360)));
                    view.Release(ViewPoint(view, new Point(140, 400)));
                    Assert.Equal(2, session.Markup.Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Rectangle_commit_keeps_selection_until_page_change_or_tool_switch()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var rectangleButton = Assert.IsType<Button>(window.FindName("RectangleButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    rectangleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangleButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 40)), 1);
                    view.Release(ViewPoint(view, new Point(40, 40)));
                    view.Press(ViewPoint(view, new Point(160, 140)), 1);
                    view.Release(ViewPoint(view, new Point(160, 140)));
                    var committed = Assert.IsType<RectangleMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Same(committed, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.False(ReferenceEquals(rectangleButton.Background, activeTool));

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    Assert.Null(session.Pages[2].Selected);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    rectangleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangleButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(160, 280)), 1);
                    view.Release(ViewPoint(view, new Point(160, 280)));
                    var second = Assert.IsType<RectangleMarkup>(session.Pages[1].Layer.Items[1]);
                    Assert.Same(second, session.Pages[1].Selected);

                    Assert.IsType<Button>(window.FindName("LineButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Escape_cancels_a_pending_rectangle_only_on_the_current_split_pane()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));

                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(3, grid.Children.Count);
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && second.RenderSize.Width > 0);

                    var rectangleButton = Assert.IsType<Button>(window.FindName("RectangleButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    rectangleButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(rectangleButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);

                    second.Press(ViewPoint(second, new Point(40, 40)), 1);
                    second.Release(ViewPoint(second, new Point(40, 40)));
                    Assert.True(session.Pages[2].Pending);
                    Activate(primary);
                    primary.Press(ViewPoint(primary, new Point(50, 50)), 1);
                    primary.Release(ViewPoint(primary, new Point(50, 50)));
                    Assert.True(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);

                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    Assert.NotEmpty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(rectangleButton.Background, activeTool));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    Activate(second);
                    RaiseEscape(window);
                    Assert.False(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(rectangleButton.Background, activeTool));
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.Empty(session.Pages[2].Layer.Items);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Cloud_tool_commits_selects_and_returns_to_idle()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var cloudButton = Assert.IsType<Button>(window.FindName("CloudButton"));

                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    cloudButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(cloudButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    var thickness = RectCloudThickness(window);
                    thickness.Text = InvariantNumber.Text(6);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => SavedThickness(settings, "Surface.Cloud.Thickness", InvariantNumber.Text(6)));

                    PlaceCloud(view, new Point(40, 40), new Point(160, 40), new Point(100, 140));
                    var clicked = Assert.IsType<CloudMarkup>(Assert.Single(session.Markup.Items));
                    Assert.Equal(6, clicked.Thickness);
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.False(ReferenceEquals(cloudButton.Background, activeTool));

                    thickness.Text = InvariantNumber.Text(8);
                    thickness.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                    ViewerTestHost.Until(() => clicked.Thickness == 8);
                    Assert.Equal(8, clicked.Thickness);

                    view.Press(ViewPoint(view, new Point(100, 70)), 1);
                    view.Release(ViewPoint(view, new Point(100, 70)));
                    Assert.Same(clicked, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);

                    view.Press(ViewPoint(view, new Point(8, 8)), 1);
                    view.Release(ViewPoint(view, new Point(8, 8)));
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(160, 200)), 1);
                    view.Release(ViewPoint(view, new Point(160, 200)));
                    view.Press(ViewPoint(view, new Point(100, 280)), 1);
                    view.Release(ViewPoint(view, new Point(100, 280)));
                    Assert.Single(session.Markup.Items);

                    cloudButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(cloudButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(40, 200)), 1);
                    view.Release(ViewPoint(view, new Point(40, 200)));
                    view.Press(ViewPoint(view, new Point(120, 200)), 1);
                    view.Release(ViewPoint(view, new Point(120, 200)));
                    Assert.True(session.Pages[1].Pending);
                    RaiseEnter(window);
                    Assert.Single(session.Markup.Items);
                    Assert.True(session.Pages[1].Pending);
                    Assert.NotEmpty(session.Pages[1].Overlay.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.True(ReferenceEquals(cloudButton.Background, activeTool));
                    view.Press(ViewPoint(view, new Point(80, 260)), 1);
                    view.Release(ViewPoint(view, new Point(80, 260)));
                    RaiseEnter(window);
                    var continued = Assert.IsType<CloudMarkup>(session.Markup.Items[1]);
                    AssertPoint(new Point(40, 200), continued.Vertices[0]);
                    Assert.Same(continued, session.Pages[1].Selected);
                    Assert.False(session.Pages[1].Pending);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.False(ReferenceEquals(cloudButton.Background, activeTool));

                    cloudButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(cloudButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    view.Press(ViewPoint(view, new Point(180, 200)), 1);
                    view.Release(ViewPoint(view, new Point(180, 200)));
                    view.Press(ViewPoint(view, new Point(280, 200)), 1);
                    view.Release(ViewPoint(view, new Point(280, 200)));
                    view.Press(ViewPoint(view, new Point(230, 280)), 1);
                    view.Release(ViewPoint(view, new Point(230, 280)));
                    view.Press(ViewPoint(view, new Point(230, 240)), 2);
                    var entered = Assert.IsType<CloudMarkup>(session.Markup.Items[2]);
                    Assert.Same(entered, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    RaiseEscape(window);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);
                    Assert.Equal(3, session.Markup.Items.Count);
                    view.Press(ViewPoint(view, new Point(40, 320)), 1);
                    view.Release(ViewPoint(view, new Point(40, 320)));
                    Assert.Equal(3, session.Markup.Items.Count);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Cloud_commit_keeps_selection_until_page_change_or_tool_switch()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var view = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => view.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var cloudButton = Assert.IsType<Button>(window.FindName("CloudButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));

                    cloudButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(cloudButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    PlaceCloud(view, new Point(40, 40), new Point(160, 40), new Point(100, 140));
                    var committed = Assert.IsType<CloudMarkup>(Assert.Single(session.Pages[1].Layer.Items));
                    Assert.Same(committed, session.Pages[1].Selected);
                    Assert.NotEmpty(session.Pages[1].Adorners.Children);
                    Assert.Equal(Visibility.Visible, stroke.Visibility);
                    Assert.False(ReferenceEquals(cloudButton.Background, activeTool));

                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered);
                    Assert.Null(session.Page(1).Selected);
                    Assert.Empty(session.Page(1).Adorners.Children);
                    Assert.Null(session.Pages[2].Selected);
                    ViewerTestHost.Until(() => stroke.Visibility == Visibility.Collapsed);

                    Assert.IsType<Button>(window.FindName("PreviousPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("1", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages[1].IsRendered);
                    cloudButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(cloudButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);
                    PlaceCloud(view, new Point(40, 200), new Point(160, 200), new Point(100, 280));
                    var second = Assert.IsType<CloudMarkup>(session.Pages[1].Layer.Items[1]);
                    Assert.Same(second, session.Pages[1].Selected);

                    Assert.IsType<Button>(window.FindName("RectangleButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar")).Visibility == Visibility.Visible);
                    Assert.Null(session.Pages[1].Selected);
                    Assert.Empty(session.Pages[1].Adorners.Children);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void Escape_cancels_a_pending_cloud_only_on_the_current_split_pane()
    {
        var settings = TempFiles.NewPath();
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            PdfDocumentBuilder.Create()
                .AddPage(page => page.AddText("Hello", 72, 520, "Helvetica", 12))
                .AddPage(page => page.AddText("World", 72, 520, "Helvetica", 12))
                .Save(path);
            ViewerTestHost.Run(() =>
            {
                var window = new SurfaceHostWindow(new UIPersistence(settings), new WindowPlacement(), HostStampLibrary.Open(settings));
                try
                {
                    window.Show();
                    WaitForSelect(window);
                    var opening = window.OpenDocumentAsync(path);
                    ViewerTestHost.Until(() => opening.IsCompleted, 10000);
                    opening.GetAwaiter().GetResult();
                    var primary = Assert.IsType<SurfacePageView>(window.FindName("PageView"));
                    var session = Assert.IsType<DocumentSession>(window.Session);
                    ViewerTestHost.Until(() => primary.RenderSize.Width > 0 && session.Pages[1].IsRendered);
                    var stroke = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
                    var grid = Assert.IsType<Grid>(window.FindName("DocumentGrid"));

                    Assert.IsType<Button>(window.FindName("SplitVerticalButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal(3, grid.Children.Count);
                    var second = ViewerTestHost.PaneView(Assert.IsType<Grid>(grid.Children[1]));
                    Assert.IsType<Button>(window.FindName("NextPageButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.Equal("2", Assert.IsType<TextBox>(window.FindName("PageField")).Text);
                    ViewerTestHost.Until(() => session.Pages.ContainsKey(2) && session.Pages[2].IsRendered && second.RenderSize.Width > 0);

                    var cloudButton = Assert.IsType<Button>(window.FindName("CloudButton"));
                    var activeTool = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
                    cloudButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    ViewerTestHost.Until(() => ReferenceEquals(cloudButton.Background, activeTool) && stroke.Visibility == Visibility.Visible);

                    second.Press(ViewPoint(second, new Point(40, 40)), 1);
                    second.Release(ViewPoint(second, new Point(40, 40)));
                    Assert.True(session.Pages[2].Pending);
                    Activate(primary);
                    primary.Press(ViewPoint(primary, new Point(50, 50)), 1);
                    primary.Release(ViewPoint(primary, new Point(50, 50)));
                    Assert.True(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);

                    RaiseEscape(window);
                    Assert.False(session.Pages[1].Pending);
                    Assert.True(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[1].Overlay.Children);
                    Assert.NotEmpty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(cloudButton.Background, activeTool));
                    Assert.Equal(Visibility.Visible, stroke.Visibility);

                    Activate(second);
                    RaiseEscape(window);
                    Assert.False(session.Pages[2].Pending);
                    Assert.Empty(session.Pages[2].Overlay.Children);
                    Assert.True(ReferenceEquals(cloudButton.Background, activeTool));
                    Assert.Empty(session.Pages[1].Layer.Items);
                    Assert.Empty(session.Pages[2].Layer.Items);
                }
                finally
                {
                    window.Close();
                    ViewerTestHost.Await(window.PlacementSaved);
                }
            });
        }
        finally
        {
            TempFiles.Delete(settings);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private static void WaitForSelect(SurfaceHostWindow window)
    {
        var select = Assert.IsType<Button>(window.FindName("NavSelectButton"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(select.Background, active));
    }

    private static ScrollViewer PaneScroll(Grid pane)
    {
        return TryPaneScroll(pane) ?? throw new InvalidOperationException("The pane has no continuous scroll viewer.");
    }

    private static ScrollViewer? TryPaneScroll(Grid pane)
    {
        foreach (UIElement child in pane.Children)
        {
            if (child is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        return null;
    }

    private static VirtualizingStackPanel FindPanel(DependencyObject root)
    {
        if (root is VirtualizingStackPanel panel)
        {
            return panel;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            try
            {
                return FindPanel(VisualTreeHelper.GetChild(root, index));
            }
            catch (InvalidOperationException)
            {
            }
        }

        throw new InvalidOperationException("The continuous host has no VirtualizingStackPanel.");
    }

    private static TextBox RectCloudThickness(SurfaceHostWindow window)
    {
        var bar = Assert.IsType<RectCloudPropertyBar>(window.FindName("RectCloudPropertyBar"));
        return Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
    }

    private static TextBox ShapeThickness(SurfaceHostWindow window)
    {
        var bar = Assert.IsType<ShapePropertyBar>(window.FindName("ShapePropertyBar"));
        return Assert.IsType<TextBox>(bar.FindName("ThicknessBox"));
    }

    private static TextBox TextBoxFontSize(TextBoxPropertyBar bar)
    {
        return Assert.IsType<TextBox>(bar.FindName("FontSizeBox"));
    }

    private static TextBox TypewriterFontSize(TypewriterPropertyBar bar)
    {
        return Assert.IsType<TextBox>(bar.FindName("FontSizeBox"));
    }

    private static void AssertTypewriterIcon(UserControl bar, string name, string file)
    {
        var button = Assert.IsType<Button>(bar.FindName(name));
        var image = Assert.IsType<Image>(button.Content);
        Assert.EndsWith(file, image.Source.ToString(), StringComparison.OrdinalIgnoreCase);
        AssertPropertyIcon(image);
    }

    private static void AssertPropertyIcon(Image image)
    {
        var size = Assert.IsType<double>(image.FindResource("App.PropertyIconHeight"));
        Assert.Equal(22d, size);
        Assert.Equal(size, image.Width);
        Assert.Equal(size, image.Height);
        Assert.Equal(size, image.ActualWidth);
        Assert.Equal(size, image.ActualHeight);
        Assert.Equal(Stretch.None, image.Stretch);
        Assert.Equal(BitmapScalingMode.NearestNeighbor, RenderOptions.GetBitmapScalingMode(image));
        var pixels = Assert.IsAssignableFrom<System.Windows.Media.Imaging.BitmapSource>(image.Source);
        Assert.Equal(22, pixels.PixelWidth);
        Assert.Equal(22, pixels.PixelHeight);
    }

    private static TextBlock? FindTypewriterLabel(TypewriterPropertyBar bar, string text)
    {
        return FindLabel(bar, text);
    }

    private static StackPanel? FindThumbRoot(DependencyObject root)
    {
        if (root is StackPanel panel && panel.Children.Count == 2)
        {
            return panel;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindThumbRoot(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static Border? FindPlaceholder(DependencyObject root)
    {
        if (root is Border border && border.Child is TextBlock)
        {
            return border;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindPlaceholder(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static Image? FindThumbImage(DependencyObject root)
    {
        if (root is Image image)
        {
            return image;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindThumbImage(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static TextBlock? FindLabel(DependencyObject root, string text)
    {
        if (root is TextBlock block && block.Text == text)
        {
            return block;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindLabel(VisualTreeHelper.GetChild(root, index), text);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void AssertTextBoxColorButton(TextBoxPropertyBar bar, string name)
    {
        var fontBox = Assert.IsType<ComboBox>(bar.FindName("FontBox"));
        var colorButton = Assert.IsType<Button>(bar.FindName(name));
        Assert.Equal(fontBox.ActualHeight, colorButton.Height);
        Assert.Equal(colorButton.Height, colorButton.Width);
        Assert.IsType<System.Windows.Shapes.Line>(bar.FindName(name + "TransparentMark"));
    }

    private static ColorPickerPalette OpenColorPalette()
    {
        ColorPickerPalette? palette = null;
        ViewerTestHost.Until(() =>
        {
            palette = FindColorPalette();
            return palette is not null;
        });
        return Assert.IsType<ColorPickerPalette>(palette);
    }

    private static ColorPickerPalette? FindColorPalette()
    {
        foreach (PresentationSource source in PresentationSource.CurrentSources)
        {
            var found = FindColorPalette(source.RootVisual);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static ColorPickerPalette? FindColorPalette(DependencyObject root)
    {
        if (root is ColorPickerPalette palette)
        {
            return palette;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindColorPalette(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void AssertFillPercent(FrameworkElement bar, string boxName = "FillOpacityBox")
    {
        var box = Assert.IsType<TextBox>(bar.FindName(boxName));
        var grid = Assert.IsType<Grid>(box.Parent);
        var percent = Assert.Single(grid.Children.OfType<TextBlock>());
        Assert.Equal("%", percent.Text);
        Assert.False(percent.IsHitTestVisible);
        Assert.Equal(HorizontalAlignment.Right, percent.HorizontalAlignment);
        Assert.Equal(VerticalAlignment.Center, percent.VerticalAlignment);
        Assert.Equal(Color.FromRgb(0x55, 0x55, 0x55), Assert.IsType<SolidColorBrush>(percent.Foreground).Color);
        Assert.DoesNotContain("%", box.Text);
        bar.UpdateLayout();
        var host = Window.GetWindow(bar) ?? bar;
        var boxStart = box.TranslatePoint(new Point(0, 0), host);
        var percentStart = percent.TranslatePoint(new Point(0, 0), host);
        var percentEnd = percent.TranslatePoint(new Point(percent.ActualWidth, percent.ActualHeight), host);
        Assert.True(percent.ActualWidth > 0);
        Assert.InRange(percentStart.X, boxStart.X, boxStart.X + box.ActualWidth);
        Assert.InRange(percentEnd.X, boxStart.X, boxStart.X + box.ActualWidth + 0.5);
        Assert.InRange(percentStart.Y, boxStart.Y, boxStart.Y + box.ActualHeight);
        Assert.InRange(percentEnd.Y, boxStart.Y, boxStart.Y + box.ActualHeight + 0.5);
    }

    private static string ReadSaved(string settings, string key)
    {
        var text = File.ReadAllText(settings);
        var marker = "\"" + key + "\":\"";
        var start = text.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(start >= 0, key);
        start += marker.Length;
        var end = text.IndexOf('"', start);
        Assert.True(end > start, key);
        return text[start..end];
    }

    private static bool SavedThickness(string settings, string key, string thickness)
    {
        try
        {
            if (!File.Exists(settings))
            {
                return false;
            }

            var text = File.ReadAllText(settings);
            return text.Contains("\"" + key + "\":\"" + thickness + "\"", StringComparison.Ordinal);
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static TextBox FindTypewriterEditor(DependencyObject root)
    {
        var editor = FindAcceptsReturn(root);
        Assert.NotNull(editor);
        return editor;
    }

    private static TextBox? FindAcceptsReturn(DependencyObject root)
    {
        if (root is TextBox box && box.AcceptsReturn)
        {
            return box;
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var found = FindAcceptsReturn(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private static void AssertPoint(Point expected, Point actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
    }

    private static void AssertRect(Rect expected, Rect actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
        Assert.Equal(expected.Width, actual.Width, 3);
        Assert.Equal(expected.Height, actual.Height, 3);
    }

    private static Point Center(Rect bounds)
    {
        return new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
    }

    private static Point ViewPoint(SurfacePageView view, Point page)
    {
        var camera = view.Camera();
        return new Point((page.X * camera.Zoom) + camera.PanX, (page.Y * camera.Zoom) + camera.PanY);
    }

    private static void ArmHighlight(SurfacePageView view, PageSurface page, Point start)
    {
        ViewerTestHost.Until(() =>
        {
            if (page.Pending)
            {
                return true;
            }

            view.Press(start, 1);
            return page.Pending;
        });
    }

    private static void RaiseEscape(Window window)
    {
        RaiseKey(window, Key.Escape);
    }

    private static void RaiseEnter(Window window)
    {
        RaiseKey(window, Key.Enter);
    }

    private static void RaiseKey(Window window, Key key)
    {
        RaiseKey((UIElement)window, key);
    }

    private static void RaiseKey(UIElement target, Key key)
    {
        var source = PresentationSource.FromVisual(target);
        Assert.NotNull(source);
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent
        };
        target.RaiseEvent(args);
    }

    private static void RaiseClick(TextBox box)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        };
        box.RaiseEvent(args);
        Assert.True(args.Handled);
    }

    private static void PlaceCloud(SurfacePageView view, Point first, Point second, Point third)
    {
        view.Press(ViewPoint(view, first), 1);
        view.Release(ViewPoint(view, first));
        view.Press(ViewPoint(view, second), 1);
        view.Release(ViewPoint(view, second));
        view.Press(ViewPoint(view, third), 1);
        view.Release(ViewPoint(view, third));
        view.Press(ViewPoint(view, first), 1);
        view.Release(ViewPoint(view, first));
    }

    private static void ChooseStamp(SurfaceHostWindow window, string name)
    {
        StartChooseStamp(window, name);
        var button = Assert.IsType<Button>(window.FindName("StampButton"));
        var fault = Assert.IsType<TextBlock>(window.FindName("Fault"));
        var active = Assert.IsType<SolidColorBrush>(window.FindResource("App.ActiveTool"));
        ViewerTestHost.Until(() => ReferenceEquals(button.Background, active) || fault.Text.Length > 0, 10000);
    }

    private static void StartChooseStamp(SurfaceHostWindow window, string name)
    {
        var button = Assert.IsType<Button>(window.FindName("StampButton"));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var menu = Assert.IsType<ContextMenu>(button.ContextMenu);
        MenuItem? chosen = null;
        foreach (var item in menu.Items)
        {
            if (item is MenuItem menuItem && Equals(menuItem.Header, name))
            {
                chosen = menuItem;
                break;
            }
        }

        Assert.NotNull(chosen);
        chosen.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    private static int StampAppearanceTemps()
    {
        return Directory.GetFiles(Path.GetTempPath(), "csi-stamp-*.pdf").Length;
    }

    private static byte[] HeavyStampPng()
    {
        const int size = 1600;
        var pixels = new byte[size * size * 4];
        for (var index = 0; index < pixels.Length; index += 4)
        {
            pixels[index + 1] = 255;
            pixels[index + 3] = (byte)(index % 17 == 0 ? 0 : 255);
        }

        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static byte[] HostStampPng()
    {
        const int size = 48;
        const int ink = 6;
        var pixels = new byte[size * size * 4];
        var origin = (size - ink) / 2;
        for (var y = origin; y < origin + ink; y++)
        {
            for (var x = origin; x < origin + ink; x++)
            {
                var pixel = ((y * size) + x) * 4;
                pixels[pixel + 1] = 255;
                pixels[pixel + 3] = 255;
            }
        }

        var bitmap = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static void Activate(SurfacePageView view)
    {
        var down = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseDownEvent
        };
        view.RaiseEvent(down);
    }

    private static void SaveHeavy(string path, int lines)
    {
        PdfDocumentBuilder.Create()
            .AddPage(page =>
            {
                var pathBuilder = page.AddPath();
                pathBuilder.MoveTo(36, 36);
                for (var index = 0; index < lines; index++)
                {
                    pathBuilder.LineTo(36 + (index % 540), 36 + ((index * 3) % 720));
                }

                pathBuilder.Stroke(global::PdfLibrary.Builder.Page.PdfColor.Black, 0.4);
            })
            .Save(path);
    }

    private static void AssertIcons(
        UIElementCollection children,
        double size,
        Thickness margin,
        params (string Name, string File, bool Enabled)[] expected)
    {
        Assert.True(children.Count >= expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            var icon = expected[index];
            AssertIcon(children[index], icon.Name, icon.File, icon.Enabled, size, margin);
        }
    }

    private static void AssertIcon(
        object? element,
        string name,
        string file,
        bool enabled,
        double size,
        Thickness margin)
    {
        var button = Assert.IsType<Button>(element);
        Assert.Equal(name, button.Name);
        Assert.Equal(enabled, button.IsEnabled);
        Assert.Equal(margin, button.Margin);
        Assert.Equal(size, button.Height);
        var image = Assert.IsType<Image>(button.Content);
        Assert.Equal(size, image.Width);
        Assert.Equal(size, image.Height);
        Assert.Equal(Stretch.None, image.Stretch);
        var bitmap = Assert.IsType<BitmapImage>(image.Source);
        Assert.EndsWith(file, bitmap.UriSource.OriginalString, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(22, bitmap.PixelWidth);
        Assert.Equal(22, bitmap.PixelHeight);
    }

    private static void AssertBarButtonSpacing(
        Border bar,
        FrameworkElement button,
        Border otherBar,
        FrameworkElement otherButton)
    {
        AssertBarButtonBottomSpacing(bar, button, otherBar, otherButton);
        Assert.Equal(
            otherButton.TranslatePoint(new Point(0, 0), otherBar).Y,
            button.TranslatePoint(new Point(0, 0), bar).Y);
    }

    private static void AssertBarButtonBottomSpacing(
        Border bar,
        FrameworkElement button,
        Border otherBar,
        FrameworkElement otherButton)
    {
        var otherBottom = otherButton.TranslatePoint(new Point(0, otherButton.ActualHeight), otherBar);
        var buttonBottom = button.TranslatePoint(new Point(0, button.ActualHeight), bar);
        Assert.Equal(otherBar.ActualHeight - otherBottom.Y, bar.ActualHeight - buttonBottom.Y);
    }

    private static void AssertNavControlHeight(Panel panel, double height)
    {
        foreach (var child in panel.Children)
        {
            if (child is Button or TextBox)
            {
                Assert.Equal(height, Assert.IsAssignableFrom<FrameworkElement>(child).ActualHeight);
            }
        }
    }

    private static void AssertNoRectangles(DependencyObject node)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            Assert.IsNotType<System.Windows.Shapes.Rectangle>(child);
            if (child is DependencyObject next)
            {
                AssertNoRectangles(next);
            }
        }
    }

    private static MenuItem Menu(DependencyObject root, string header)
    {
        return FindMenu(root, header) ?? throw new InvalidOperationException(header);
    }

    private static MenuItem? FindMenu(DependencyObject root, string header)
    {
        if (root is MenuItem item && Equals(item.Header, header))
        {
            return item;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is DependencyObject node && FindMenu(node, header) is MenuItem found)
            {
                return found;
            }
        }

        return null;
    }

    private static void AssertHostPixel(
        RenderTargetBitmap bitmap,
        SurfacePageView view,
        Window window,
        double x,
        double y,
        Color expected)
    {
        var point = view.TranslatePoint(new Point(x, y), window);
        var px = Math.Clamp((int)Math.Floor(point.X), 0, bitmap.PixelWidth - 1);
        var py = Math.Clamp((int)Math.Floor(point.Y), 0, bitmap.PixelHeight - 1);
        var pixels = new byte[4];
        bitmap.CopyPixels(new Int32Rect(px, py, 1, 1), pixels, 4, 0);
        var actual = Color.FromRgb(pixels[2], pixels[1], pixels[0]);
        Assert.Equal(expected, actual);
    }
}
