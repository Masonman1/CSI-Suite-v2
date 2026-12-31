Success: Packet 3 — Bookmark page-number display.
Files: src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/BookmarkEditTests.cs, src/Libs/PdfViewer.Tests/BookmarkPageDisplayTests.cs, src/Libs/PdfViewer.Tests/BookmarkPageOrderTests.cs, src/Libs/PdfViewer.Tests/DocumentPaneTabs.cs, src/Libs/PdfViewer.Tests/NavigationSessionTests.cs, src/Libs/PdfViewer/BookmarkPageOrder.cs, src/Libs/PdfViewer/Surface/BookmarkHeader.cs, src/Libs/PdfViewer/Surface/BookmarkShowPage.cs, src/Libs/PdfViewer/Surface/NavigationList.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: ShowBookmarkPages became a public DP so the CheckBox can bind to it, and toolbar buttons after the bar's existing clip point still clip at the default pane width (pre-existing since df0a980) while the Show page toggle is docked right and stays reachable.
Notes for next session:
- NavigationList.BindBookmarks computes BookmarkPageOrder.OutOfOrder for the session being built and passes that set through CreateBookmark.
- ShowBookmarkPages is the single toggle source; the CheckBox binds TwoWay, and persist is subscribed after the startup load.
- BookmarkHeader.ToString returns the title; rename edits only the title and keeps the page column.
