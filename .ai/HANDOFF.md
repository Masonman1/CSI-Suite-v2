Success: Restore bookmark highlight on click and follow page changes
Files: src/Libs/PdfViewer.Tests/BookmarkSelectionTests.cs, src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: root cause was inactive selection brush after page focus (present since before df0a980), plus page-follow bookmark selection lost in 572c7e0; highlight now uses active colors when unfocused; page-follow picks first bookmark tagged with the visual page and keeps the previous selection when none matches; verification is by BookmarkSelectionTests (host screenshots are supplementary, not evidence).
Notes for next session:
- SessionBookmarkTree maps inactive selection brushes to the active highlight colors so a selected bookmark stays visible after FocusPage.
- ChromeNavigationSync.SyncChrome selects the first TreeViewItem whose Tag equals the visual page, and leaves the previous selection when none matches.
- BookmarkSelectionTests covers click, next/prev/thumbnail/page field, tabs, and split-pane focus.
