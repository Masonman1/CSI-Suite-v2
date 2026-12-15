Success: Collapse small duplicates.
Files: src/Libs/Common.Core/PersistenceFault.cs, src/Libs/Common.Core.Tests/PersistenceFaultTests.cs, src/Libs/PdfViewer/PagePoint.cs, src/Libs/PdfViewer/CropSession.cs, src/Libs/PdfViewer/PdfBookmark.cs, src/Libs/PdfViewer/PdfBookmarkEdits.cs, src/Libs/PdfViewer/OutlineRename.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Apps/Playground.App/MainWindowViewModel.cs, src/Apps/PdfViewer.App/App.xaml.cs, src/Apps/PdfViewer.App/MainWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The shared catch is IOException, UnauthorizedAccessException, and JsonException, the three types both apps already catch.
Notes for next session:
- Clamp, default bookmark title, three-type catch, and Container/Contains now have one owner each.
- PersistenceFault matches IOException, UnauthorizedAccessException, and JsonException.
- PdfBookmark.DefaultTitle is the only default bookmark title.
