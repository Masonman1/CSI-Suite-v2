Success: PdfViewer.App opens and runs entirely on DocumentSession / PageSurface. The old viewer control is no longer shown or started from this app.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowCloseTests.cs, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/PdfViewer.App.Tests/MainWindowViewModelTests.cs, src/Apps/PdfViewer.App/App.xaml.cs, src/Apps/PdfViewer.App/IPdfHostShell.cs, src/Apps/PdfViewer.App/LibraryStamp.cs, src/Apps/PdfViewer.App/MainWindow.xaml, src/Apps/PdfViewer.App/MainWindow.xaml.cs, src/Apps/PdfViewer.App/MainWindowViewModel.cs, src/Apps/Playground.App.Tests/SurfaceHostCloseTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/App.xaml.cs, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- SurfaceHostWindow is the one host, in the PdfViewer library. Playground and PdfViewer.App both open it. PdfViewer.App sets the title to PDF Viewer.
- PdfViewerControl and MarkupMode stay in the tree and are not started by either app.
- This work is only on rewrite/viewer-surface. Do not merge it.
