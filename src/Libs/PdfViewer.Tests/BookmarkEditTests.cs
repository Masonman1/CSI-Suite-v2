using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PdfLibrary.Builder;
using PdfLibrary.Builder.Page;
using PdfViewer;
using PdfViewer.Surface;
using Xunit;

namespace PdfViewer.Tests;

public sealed class BookmarkEditTests
{
    [Fact]
    public void Buttons_disable_when_the_selection_has_no_valid_target()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.True(Enabled(window, "BookmarkRenameButton"));
            Assert.True(Enabled(window, "BookmarkDeleteButton"));
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.True(Enabled(window, "BookmarkSetDestinationButton"));

            Select(window, "Gamma");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.False(Enabled(window, "BookmarkMoveDownButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));

            Select(window, "Beta");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            AssertNoGoToBookmark(window.CurrentBookmarkTree);
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteEmpty, (window, _) =>
        {
            ShowBookmarks(window);
            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.False(Enabled(window, "BookmarkRenameButton"));
            Assert.False(Enabled(window, "BookmarkDeleteButton"));
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.False(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.False(Enabled(window, "BookmarkSetDestinationButton"));
        });

        WithHost(WriteNested, (window, _) =>
        {
            ShowBookmarks(window);
            Select(window, "E2.01");
            Assert.False(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.False(Enabled(window, "BookmarkIndentButton"));
            Assert.True(Enabled(window, "BookmarkOutdentButton"));

            Select(window, "E3.01");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            Assert.True(Enabled(window, "BookmarkOutdentButton"));
        });
    }

    [Fact]
    public void Each_bookmark_operation_updates_memory_and_leaves_the_file_unchanged()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkNewButton");
                AssertSelected(window, "Bookmark");
                Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
                Assert.Equal(2, Memory(window)[2].Page);
            });

            Select(window, "Bookmark");
            AssertUnchanged(window, path, () =>
            {
                Rename(window, "Chapter");
                AssertSelected(window, "Chapter");
                Assert.Equal(["Alpha", "Beta", "Chapter", "Gamma"], MemoryTitles(window));
            });

            Select(window, "Chapter");
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkMoveDownButton");
                AssertSelected(window, "Chapter");
                Assert.Equal(["Alpha", "Beta", "Gamma", "Chapter"], MemoryTitles(window));
            });

            Select(window, "Chapter");
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkMoveUpButton");
                AssertSelected(window, "Chapter");
                Assert.Equal(["Alpha", "Beta", "Chapter", "Gamma"], MemoryTitles(window));
            });

            Select(window, "Chapter");
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkIndentButton");
                AssertSelected(window, "Chapter");
                Assert.Equal(["Alpha", "Beta", "Gamma"], MemoryTitles(window));
                Assert.Equal(["Chapter"], Titles(Memory(window)[1].Children));
            });

            Select(window, "Chapter");
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkOutdentButton");
                AssertSelected(window, "Chapter");
                Assert.Equal(["Alpha", "Beta", "Chapter", "Gamma"], MemoryTitles(window));
                Assert.Empty(Memory(window)[1].Children);
            });

            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkSetDestinationButton");
                AssertSelected(window, "Alpha");
                Assert.Equal(4, Memory(window)[0].Page);
                Assert.Equal(2, Memory(window)[1].Page);
            });

            Select(window, "Chapter");
            AssertUnchanged(window, path, () =>
            {
                Click(window, "BookmarkDeleteButton");
                AssertSelected(window, "Gamma");
                Assert.Equal(["Alpha", "Beta", "Gamma"], MemoryTitles(window));
            });
        });
    }

    [Fact]
    public void Second_edit_applies_immediately_without_writing_the_file()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.True(Enabled(window, "BookmarkDeleteButton"));
            AssertSelected(window, "Bookmark");
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));

            Click(window, "BookmarkDeleteButton");
            AssertSelected(window, "Gamma");
            Assert.Equal(["Alpha", "Beta", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
        });
    }

    [Fact]
    public void Unrelated_persist_leaves_bookmark_edits_enabled_and_unwritten()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Click(window, "HighlightButton");
            ViewerTestHost.Until(() =>
            {
                var highlight = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
                return highlight.Visibility == Visibility.Visible;
            });
            Select(window, "Beta");

            Click(window, "BookmarkRenameButton");
            var item = Assert.IsType<TreeViewItem>(window.CurrentBookmarkTree.SelectedItem);
            var edit = EditBox(item);
            edit.Text = "Chapter";

            var bar = Assert.IsType<HighlightPropertyBar>(window.FindName("HighlightPropertyBar"));
            var opacity = Assert.IsType<TextBox>(bar.FindName("OpacityBox"));
            opacity.Text = "40";
            opacity.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            window.UpdateLayout();

            Assert.True(Enabled(window, "BookmarkNewButton"));
            Assert.True(Enabled(window, "BookmarkRenameButton"));
            Assert.True(Enabled(window, "BookmarkDeleteButton"));
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            Assert.True(Enabled(window, "BookmarkMoveDownButton"));
            Assert.True(Enabled(window, "BookmarkIndentButton"));
            Assert.False(Enabled(window, "BookmarkOutdentButton"));
            Assert.True(Enabled(window, "BookmarkSetDestinationButton"));

            var before = Hash(path);
            edit.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            window.UpdateLayout();
            AssertSelected(window, "Chapter");
            Assert.Equal(["Alpha", "Chapter", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));

            Click(window, "BookmarkMoveDownButton");
            AssertSelected(window, "Chapter");
            Assert.Equal(["Alpha", "Gamma", "Chapter"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["Alpha", "Gamma", "Chapter"], DiskTitles(path));
        });
    }

    [Fact]
    public void New_writes_a_sibling_bookmark_for_the_current_page()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            AssertSelected(window, "Bookmark");
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
            Assert.Equal(2, Memory(window)[2].Page);
            AssertSetToCurrentPageMenu(Find(window.CurrentBookmarkTree, "Bookmark"));
            Assert.Equal(before, Hash(path));
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], DiskTitles(path));
            Assert.Equal(2, Disk(path)[2].Page);
        });

        WithHost(WriteEmpty, (window, path) =>
        {
            ShowBookmarks(window);
            Click(window, "NextPageButton");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            AssertSelected(window, "Bookmark");
            Assert.Equal(["Bookmark"], MemoryTitles(window));
            Assert.Equal(2, Memory(window)[0].Page);
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["Bookmark"], DiskTitles(path));
            Assert.Equal(2, Disk(path)[0].Page);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "E2.01");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            AssertSelected(window, "Bookmark");
            var sheets = Memory(window)[2];
            Assert.Equal(["E2.01", "Bookmark", "E3.01", "E4.01"], Titles(sheets.Children));
            Assert.Equal(8, sheets.Children[1].Page);
            Assert.Equal("Bookmark", Header(Find(window.CurrentBookmarkTree, "Sheets").Items[1]));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            sheets = Disk(path)[2];
            Assert.Equal(["E2.01", "Bookmark", "E3.01", "E4.01"], Titles(sheets.Children));
            Assert.Equal(8, sheets.Children[1].Page);
        });
    }

    [Fact]
    public void New_enters_edit_mode_with_the_default_title_selected()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var page = PageText(window);
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            AssertEditing(window, "Bookmark");
            AssertSelected(window, "Bookmark");
            AssertHighlighted(window, "Bookmark");
            Assert.Equal(page, PageText(window));
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            Assert.Equal("8", PageText(window));
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            AssertEditing(window, "Bookmark");
            AssertSelected(window, "Bookmark");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            Assert.False(Find(window.CurrentBookmarkTree, "E2.01").IsSelected);
            AssertHighlighted(window, "Bookmark");
            Assert.Equal("8", PageText(window));
            Assert.Equal(["E2.01", "Bookmark", "E3.01", "E4.01"], Titles(Memory(window)[2].Children));
            Assert.Equal(8, Memory(window)[2].Children[1].Page);
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
        });
    }

    [Fact]
    public void New_commits_the_typed_title_on_enter_without_writing_the_file()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            var edit = AssertEditing(window, "Bookmark");
            edit.SelectedText = "Chapter";
            Press(edit, Key.Enter);
            window.UpdateLayout();
            AssertSelected(window, "Chapter");
            AssertHighlighted(window, "Chapter");
            Assert.Equal(["Alpha", "Beta", "Chapter", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.True(Session(window).IsDirty);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            var edit = AssertEditing(window, "Bookmark");
            edit.SelectedText = "Sheet two-b";
            Press(edit, Key.Enter);
            window.UpdateLayout();
            AssertSelected(window, "Sheet two-b");
            AssertHighlighted(window, "Sheet two-b");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            Assert.Equal(["E2.01", "Sheet two-b", "E3.01", "E4.01"], Titles(Memory(window)[2].Children));
            Assert.Equal("8", PageText(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
        });
    }

    [Fact]
    public void New_commits_the_typed_title_when_the_editor_loses_focus()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            var edit = AssertEditing(window, "Bookmark");
            edit.SelectedText = "Appendix";
            edit.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            window.UpdateLayout();
            AssertSelected(window, "Appendix");
            AssertHighlighted(window, "Appendix");
            Assert.Equal(["Alpha", "Beta", "Appendix", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
        });
    }

    [Fact]
    public void New_escape_keeps_the_bookmark_titled_bookmark()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            var edit = AssertEditing(window, "Bookmark");
            edit.SelectedText = "Draft";
            Press(edit, Key.Escape);
            window.UpdateLayout();
            AssertSelected(window, "Bookmark");
            AssertHighlighted(window, "Bookmark");
            Assert.Null(Assert.IsType<BookmarkHeader>(Find(window.CurrentBookmarkTree, "Bookmark").Header).Editor);
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            var edit = AssertEditing(window, "Bookmark");
            Press(edit, Key.Escape);
            window.UpdateLayout();
            AssertSelected(window, "Bookmark");
            AssertHighlighted(window, "Bookmark");
            Assert.Equal(["E2.01", "Bookmark", "E3.01", "E4.01"], Titles(Memory(window)[2].Children));
            Assert.Equal("8", PageText(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);
        });
    }

    [Fact]
    public void Rename_writes_the_selected_title_including_nested_items()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Rename(window, "Chapter");
            AssertSelected(window, "Chapter");
            Assert.Equal(["Alpha", "Chapter", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["Alpha", "Chapter", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            AssertSelected(window, "E3.01");
            var before = Hash(path);
            Rename(window, "Sheet three");
            AssertSelected(window, "Sheet three");
            Assert.Equal(["E2.01", "Sheet three", "E4.01"], Titles(Memory(window)[2].Children));
            AssertHighlighted(window, "Sheet three");
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["E2.01", "Sheet three", "E4.01"], Titles(Disk(path)[2].Children));
        });
    }

    [Fact]
    public void Delete_removes_the_selected_bookmark_and_its_subtree()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkDeleteButton");
            AssertSelected(window, "Gamma");
            Assert.Equal(["Alpha", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["Alpha", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Sheets");
            var before = Hash(path);
            Click(window, "BookmarkDeleteButton");
            AssertSelected(window, "Index");
            Assert.Equal(["Cover", "Index"], MemoryTitles(window));
            Assert.Empty(Memory(window)[1].Children);
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["Cover", "Index"], DiskTitles(path));
            Assert.Empty(Disk(path)[1].Children);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            var before = Hash(path);
            Click(window, "BookmarkDeleteButton");
            AssertSelected(window, "E4.01");
            Assert.Equal(["E2.01", "E4.01"], Titles(Memory(window)[2].Children));
            AssertHighlighted(window, "E4.01");
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(["E2.01", "E4.01"], Titles(Disk(path)[2].Children));
        });
    }

    [Fact]
    public void Move_up_and_down_reorder_siblings_including_nested_items()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            Assert.True(Enabled(window, "BookmarkMoveUpButton"));
            AssertSelected(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkMoveUpButton");
            AssertSelected(window, "Beta");
            Assert.Equal("Beta", Header(window.CurrentBookmarkTree.Items[0]));
            Assert.Equal(["Beta", "Alpha", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Click(window, "BookmarkMoveDownButton");
            AssertSelected(window, "Beta");
            Assert.Equal("Alpha", Header(window.CurrentBookmarkTree.Items[0]));
            Assert.Equal(["Alpha", "Beta", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));

            Save(window);
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            var before = Hash(path);
            Click(window, "BookmarkMoveUpButton");
            AssertSelected(window, "E3.01");
            Assert.Equal("E3.01", Header(Find(window.CurrentBookmarkTree, "Sheets").Items[0]));
            Assert.Equal(["E3.01", "E2.01", "E4.01"], Titles(Memory(window)[2].Children));
            AssertHighlighted(window, "E3.01");
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Click(window, "BookmarkMoveDownButton");
            AssertSelected(window, "E3.01");
            Assert.Equal("E2.01", Header(Find(window.CurrentBookmarkTree, "Sheets").Items[0]));
            Assert.Equal(["E2.01", "E3.01", "E4.01"], Titles(Memory(window)[2].Children));
            Assert.Equal(before, Hash(path));

            Save(window);
            Assert.Equal(["E2.01", "E3.01", "E4.01"], Titles(Disk(path)[2].Children));
        });
    }

    [Fact]
    public void Indent_and_outdent_change_nesting_and_write_the_outline()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkIndentButton");
            Assert.Equal(2, window.CurrentBookmarkTree.Items.Count);
            Assert.Single(Find(window.CurrentBookmarkTree, "Alpha").Items);
            AssertSelected(window, "Beta");
            Assert.Equal(["Alpha", "Gamma"], MemoryTitles(window));
            Assert.Equal(["Beta"], Titles(Memory(window)[0].Children));
            Assert.True(Enabled(window, "BookmarkOutdentButton"));
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Click(window, "BookmarkOutdentButton");
            Assert.Equal(3, window.CurrentBookmarkTree.Items.Count);
            AssertSelected(window, "Beta");
            Assert.Equal(["Alpha", "Beta", "Gamma"], MemoryTitles(window));
            Assert.Empty(Memory(window)[0].Children);
            Assert.Equal(before, Hash(path));

            Save(window);
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.Empty(Disk(path)[0].Children);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E3.01");
            var before = Hash(path);
            Click(window, "BookmarkIndentButton");
            AssertSelected(window, "E3.01");
            Assert.Single(Find(window.CurrentBookmarkTree, "E2.01").Items);
            var sheets = Memory(window)[2];
            Assert.Equal(["E2.01", "E4.01"], Titles(sheets.Children));
            Assert.Equal(["E3.01"], Titles(sheets.Children[0].Children));
            AssertHighlighted(window, "E3.01");
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Click(window, "BookmarkOutdentButton");
            AssertSelected(window, "E3.01");
            Assert.Equal(3, Find(window.CurrentBookmarkTree, "Sheets").Items.Count);
            Assert.Equal(["E2.01", "E3.01", "E4.01"], Titles(Memory(window)[2].Children));
            Assert.Empty(Memory(window)[2].Children[0].Children);
            Assert.Equal(before, Hash(path));

            Save(window);
            Assert.Equal(["E2.01", "E3.01", "E4.01"], Titles(Disk(path)[2].Children));
            Assert.Empty(Disk(path)[2].Children[0].Children);
        });
    }

    [Fact]
    public void Set_destination_points_the_selected_bookmark_at_the_current_page()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            AssertSelected(window, "Alpha");
            var before = Hash(path);
            Click(window, "BookmarkSetDestinationButton");
            AssertSelected(window, "Alpha");
            Assert.Equal(4, Find(window.CurrentBookmarkTree, "Alpha").Tag);
            Assert.Equal(2, Memory(window)[1].Page);
            Assert.Equal(4, Memory(window)[0].Page);
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(2, Disk(path)[1].Page);
            Assert.Equal(4, Disk(path)[0].Page);
        });

        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            Assert.Equal("8", PageText(window));
            Click(window, "NextPageButton");
            Assert.Equal("9", PageText(window));
            AssertSelected(window, "E2.01");
            var before = Hash(path);
            Click(window, "BookmarkSetDestinationButton");
            AssertSelected(window, "E2.01");
            Assert.Equal(9, Find(window.CurrentBookmarkTree, "E2.01").Tag);
            Assert.Equal(9, Memory(window)[2].Children[0].Page);
            Assert.Equal(14, Memory(window)[2].Children[1].Page);
            AssertHighlighted(window, "E2.01");
            Assert.Equal(before, Hash(path));
            Assert.True(Session(window).IsDirty);

            Save(window);
            Assert.Equal(9, Disk(path)[2].Children[0].Page);
            Assert.Equal(14, Disk(path)[2].Children[1].Page);
        });
    }

    [Fact]
    public void Nested_click_still_selects_the_child_on_the_first_click_after_an_edit()
    {
        WithHost(WriteNested, (window, path) =>
        {
            ShowBookmarks(window);
            ClickBookmark(window, "E2.01");
            AssertSelected(window, "E2.01");
            AssertHighlighted(window, "E2.01");
            ClickBookmark(window, "E3.01");
            Assert.Equal("14", PageText(window));
            AssertSelected(window, "E3.01");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            AssertHighlighted(window, "E3.01");
            var before = Hash(path);
            Rename(window, "Third");
            AssertSelected(window, "Third");
            Assert.Equal("Third", Memory(window)[2].Children[1].Title);
            Assert.Equal(before, Hash(path));
            ClickBookmark(window, "E4.01");
            Assert.Equal("18", PageText(window));
            AssertSelected(window, "E4.01");
            Assert.False(Find(window.CurrentBookmarkTree, "Sheets").IsSelected);
            AssertHighlighted(window, "E4.01");

            Save(window);
            Assert.Equal("Third", Disk(path)[2].Children[1].Title);
        });
    }

    [Fact]
    public void Pending_markup_and_an_outline_edit_stay_off_disk_until_explicit_save()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            var session = Session(window);
            session.Page(1).Layer.Add(new HighlightMarkup([new Rect(36, 36, 48, 12)], Colors.Yellow, SurfaceHighlightDefaults.FallbackOpacity));
            Assert.True(session.IsDirty);
            Select(window, "Beta");
            var before = Hash(path);
            Click(window, "BookmarkNewButton");
            AssertSelected(window, "Bookmark");
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
            Assert.Equal(before, Hash(path));
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.Empty(SurfaceMarkupFile.Read(File.ReadAllBytes(path)));
            Assert.True(session.IsDirty);
            Assert.IsType<HighlightMarkup>(Assert.Single(session.Page(1).Layer.Items));

            Save(window);
            Assert.False(session.IsDirty);
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], DiskTitles(path));
            Assert.Contains(SurfaceMarkupFile.Read(File.ReadAllBytes(path)), item => item.Page == 1 && item.Markup is HighlightMarkup);
        });
    }

    [Fact]
    public void Bookmark_edit_keeps_an_already_dirty_document_dirty_and_unwritten()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            var session = Session(window);
            session.Page(1).Layer.Add(new HighlightMarkup([new Rect(36, 36, 48, 12)], Colors.Yellow, SurfaceHighlightDefaults.FallbackOpacity));
            Assert.True(session.IsDirty);
            var before = Hash(path);
            Select(window, "Beta");
            Click(window, "BookmarkNewButton");
            AssertSelected(window, "Bookmark");
            Assert.Equal(["Alpha", "Beta", "Bookmark", "Gamma"], MemoryTitles(window));
            Assert.True(session.IsDirty);
            Assert.Equal(before, Hash(path));
            Assert.Equal(["Alpha", "Beta", "Gamma"], DiskTitles(path));
            Assert.Empty(SurfaceMarkupFile.Read(File.ReadAllBytes(path)));
        });
    }

    [Fact]
    public void New_and_set_destination_survive_a_page_reorder_followed_by_save()
    {
        WithHost(WriteFlat, (window, path) =>
        {
            ShowBookmarks(window);
            Click(window, "NextPageButton");
            Assert.Equal("2", PageText(window));
            Click(window, "BookmarkNewButton");
            AssertSelected(window, "Bookmark");
            var created = FindBookmark(Memory(window), "Bookmark");
            Assert.Equal(2, created.Page);

            Select(window, "Alpha");
            Click(window, "LastPageButton");
            Assert.Equal("4", PageText(window));
            Click(window, "BookmarkSetDestinationButton");
            Assert.Equal(4, FindBookmark(Memory(window), "Alpha").Page);

            var session = Session(window);
            Assert.True(session.MovePage(1, 0));
            Assert.Equal(2, session.IdentityAt(0));
            Assert.Equal(1, session.IdentityAt(1));
            created = FindBookmark(session.Bookmarks, "Bookmark");
            Assert.Equal(2, session.IdentityAt(created.Page!.Value - 1));
            Assert.Equal(4, session.IdentityAt(FindBookmark(session.Bookmarks, "Alpha").Page!.Value - 1));

            Assert.True(session.MovePage(0, 3));
            created = FindBookmark(session.Bookmarks, "Bookmark");
            Assert.Equal(2, session.IdentityAt(created.Page!.Value - 1));
            Assert.Equal(4, session.IdentityAt(FindBookmark(session.Bookmarks, "Alpha").Page!.Value - 1));

            Save(window);
            using var loaded = new DocumentSession();
            ViewerTestHost.Open(loaded, path);
            Assert.Equal(4, FindBookmark(Disk(path), "Alpha").Page);
            Assert.Equal(3, FindBookmark(Disk(path), "Bookmark").Page);
            Assert.Equal(4, FindBookmark(loaded.Bookmarks, "Alpha").Page);
            Assert.Equal(3, FindBookmark(loaded.Bookmarks, "Bookmark").Page);
        });
    }

    private static void WithHost(Action<string> write, Action<SurfaceHostWindow, string> body)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".pdf");
        var storePath = Path.Combine(Path.GetTempPath(), "csi-bookmark-edit-" + Guid.NewGuid().ToString("N"), "ui.json");
        try
        {
            write(path);
            ViewerTestHost.Run(() =>
            {
                var window = DocumentPaneTabs.OpenHost(storePath);
                try
                {
                    ViewerTestHost.Await(window.OpenDocumentAsync(path));
                    ViewerTestHost.Until(() => window.Session is DocumentSession session && session.PageCount > 0, 10000);
                    window.UpdateLayout();
                    body(window, path);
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
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            var directory = Path.GetDirectoryName(storePath);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static void ShowBookmarks(SurfaceHostWindow window)
    {
        var tabs = Assert.IsType<TabControl>(Assert.IsType<Border>(window.FindName("SidePane")).Child);
        Assert.IsType<TabItem>(tabs.Items[1]).IsSelected = true;
        window.UpdateLayout();
    }

    private static void Select(SurfaceHostWindow window, string title)
    {
        Find(window.CurrentBookmarkTree, title).IsSelected = true;
        window.UpdateLayout();
    }

    private static void ClickBookmark(SurfaceHostWindow window, string title)
    {
        var tree = window.CurrentBookmarkTree;
        var item = Find(tree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        Keyboard.Focus(item);
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        });
        item.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent
        });
        tree.UpdateLayout();
    }

    private static void Rename(SurfaceHostWindow window, string title)
    {
        Click(window, "BookmarkRenameButton");
        var item = Assert.IsType<TreeViewItem>(window.CurrentBookmarkTree.SelectedItem);
        var edit = EditBox(item);
        edit.Text = title;
        edit.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
        window.UpdateLayout();
    }

    private static TextBox EditBox(TreeViewItem item)
    {
        var header = Assert.IsType<BookmarkHeader>(item.Header);
        return Assert.IsType<TextBox>(header.Editor);
    }

    private static TextBox AssertEditing(SurfaceHostWindow window, string title)
    {
        var item = Assert.IsType<TreeViewItem>(window.CurrentBookmarkTree.SelectedItem);
        var edit = EditBox(item);
        Assert.Equal(title, edit.Text);
        Assert.True(edit.IsKeyboardFocused);
        Assert.Same(edit, Keyboard.FocusedElement);
        Assert.Equal(0, edit.SelectionStart);
        Assert.Equal(title.Length, edit.SelectionLength);
        return edit;
    }

    private static void Press(TextBox edit, Key key)
    {
        var source = PresentationSource.FromVisual(edit);
        Assert.NotNull(source);
        edit.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = Keyboard.KeyDownEvent
        });
    }

    private static void Click(SurfaceHostWindow window, string name)
    {
        Assert.IsType<Button>(window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
    }

    private static void Save(SurfaceHostWindow window)
    {
        var session = Session(window);
        Assert.True(session.IsDirty);
        Assert.IsType<MenuItem>(window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        window.UpdateLayout();
        ViewerTestHost.Until(() => !session.IsDirty);
        Assert.False(session.IsDirty);
    }

    private static bool Enabled(SurfaceHostWindow window, string name)
    {
        return Assert.IsType<Button>(window.FindName(name)).IsEnabled;
    }

    private static void AssertUnchanged(SurfaceHostWindow window, string path, Action edit)
    {
        var before = Hash(path);
        edit();
        Assert.Equal(before, Hash(path));
        Assert.True(Session(window).IsDirty);
    }

    private static DocumentSession Session(SurfaceHostWindow window)
    {
        return Assert.IsType<DocumentSession>(window.Session);
    }

    private static IReadOnlyList<PdfBookmark> Memory(SurfaceHostWindow window)
    {
        return Session(window).Bookmarks;
    }

    private static string[] MemoryTitles(SurfaceHostWindow window)
    {
        return Titles(Memory(window));
    }

    private static IReadOnlyList<PdfBookmark> Disk(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return PdfPageImport.Bookmarks(memory.ToArray());
    }

    private static string[] DiskTitles(string path)
    {
        return Titles(Disk(path));
    }

    private static string Hash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static string[] Titles(IReadOnlyList<PdfBookmark> bookmarks)
    {
        var titles = new string[bookmarks.Count];
        for (var index = 0; index < bookmarks.Count; index++)
        {
            titles[index] = bookmarks[index].Title;
        }

        return titles;
    }

    private static void AssertSelected(SurfaceHostWindow window, string title)
    {
        var tree = window.CurrentBookmarkTree;
        var item = Find(tree, title);
        Assert.True(item.IsSelected);
        Assert.Same(item, tree.SelectedItem);
    }

    private static void AssertHighlighted(SurfaceHostWindow window, string title)
    {
        var item = Find(window.CurrentBookmarkTree, title);
        item.ApplyTemplate();
        item.UpdateLayout();
        var header = HeaderBorder(item);
        Assert.NotNull(header);
        var brush = Assert.IsType<System.Windows.Media.SolidColorBrush>(header.Background);
        Assert.Equal(SystemColors.HighlightColor, brush.Color);
    }

    private static void AssertNoGoToBookmark(ItemsControl parent)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            AssertSetToCurrentPageMenu(item);
            AssertNoGoToBookmark(item);
        }
    }

    private static void AssertSetToCurrentPageMenu(TreeViewItem item)
    {
        var menu = Assert.IsType<ContextMenu>(item.ContextMenu);
        var items = menu.Items.OfType<MenuItem>().ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal("Set to Current Page", items[0].Header);
        Assert.Equal("Move page…", items[1].Header);
        Assert.DoesNotContain(menu.Items.OfType<MenuItem>(), entry => Equals(entry.Header, "Go to bookmark"));
    }

    private static PdfBookmark FindBookmark(IReadOnlyList<PdfBookmark> bookmarks, string title)
    {
        if (TryFindBookmark(bookmarks, title) is PdfBookmark found)
        {
            return found;
        }

        throw new InvalidOperationException("Bookmark '" + title + "' is not in the tree.");
    }

    private static PdfBookmark? TryFindBookmark(IReadOnlyList<PdfBookmark> bookmarks, string title)
    {
        foreach (var bookmark in bookmarks)
        {
            if (bookmark.Title == title)
            {
                return bookmark;
            }

            if (TryFindBookmark(bookmark.Children, title) is PdfBookmark nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static TreeViewItem Find(ItemsControl parent, string title)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            if (Header(item) == title)
            {
                return item;
            }

            if (item.Items.Count > 0 && TryFind(item, title) is TreeViewItem nested)
            {
                return nested;
            }
        }

        throw new InvalidOperationException("Bookmark '" + title + "' is not in the tree.");
    }

    private static TreeViewItem? TryFind(ItemsControl parent, string title)
    {
        foreach (var entry in parent.Items)
        {
            var item = Assert.IsType<TreeViewItem>(entry);
            if (Header(item) == title)
            {
                return item;
            }

            if (TryFind(item, title) is TreeViewItem nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static string Header(object entry)
    {
        var header = Assert.IsType<TreeViewItem>(entry).Header;
        return header is TextBox edit ? edit.Text : header?.ToString() ?? string.Empty;
    }

    private static Border? HeaderBorder(DependencyObject root)
    {
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, index);
            if (child is Border border && border.Name == "Bd")
            {
                return border;
            }

            if (HeaderBorder(child) is Border nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static string PageText(SurfaceHostWindow window)
    {
        return Assert.IsType<TextBox>(window.FindName("PageField")).Text;
    }

    private static void WriteFlat(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(item => item.AddText("One", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Two", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Three", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Four", 72, 520, "Helvetica", 12))
            .AddBookmark("Alpha", 0)
            .AddBookmark("Beta", 1)
            .AddBookmark("Gamma", 2)
            .Save(path);
    }

    private static void WriteEmpty(string path)
    {
        PdfDocumentBuilder.Create()
            .AddPage(item => item.AddText("One", 72, 520, "Helvetica", 12))
            .AddPage(item => item.AddText("Two", 72, 520, "Helvetica", 12))
            .Save(path);
    }

    private static void WriteNested(string path)
    {
        var builder = PdfDocumentBuilder.Create();
        for (var page = 1; page <= 20; page++)
        {
            var number = page;
            builder.AddPage(new PdfSize(1224, 792), item => item.AddText("Page " + number, 72, 520, "Helvetica", 12));
        }

        builder.AddBookmark("Cover", bookmark => bookmark.ToPage(0).FitPage());
        builder.AddBookmark("Index", bookmark => bookmark.ToPage(3).FitPage());
        builder.AddBookmark("Sheets", bookmark => bookmark
            .ToPage(7)
            .AddChild("E2.01", child => child.ToPage(7).FitPage())
            .AddChild("E3.01", child => child.ToPage(13).FitPage())
            .AddChild("E4.01", child => child.ToPage(17).FitPage()));
        builder.Save(path);
    }
}
