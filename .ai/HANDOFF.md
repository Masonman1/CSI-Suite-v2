Success: Chrome and navigation sync move out of SurfaceHostWindow
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- ChromeNavigationSync owns the page field, page label, first/previous/next/last buttons, bookmark selection, SyncChrome, and EnableNavigation.
- SurfaceHostWindow calls ChromeNavigationSync and no longer keeps SyncChrome, EnableNavigation, page-field handlers, or bookmark-selection logic.
- Changing the focused pane still updates the page field, label, and button enabled state; selecting a bookmark or typing a page number still shows that page.
