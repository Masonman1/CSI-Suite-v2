Success: Add a standalone PDF viewer host app that can be launched with F5.
Files: src/Apps/PdfViewer.App/PdfViewer.App.csproj, src/Apps/PdfViewer.App/App.xaml, src/Apps/PdfViewer.App/App.xaml.cs, src/Apps/PdfViewer.App/IPdfHostShell.cs, src/Apps/PdfViewer.App/WindowPlacement.cs, src/Apps/PdfViewer.App/MainWindowViewModel.cs, src/Apps/PdfViewer.App/MainWindow.xaml, src/Apps/PdfViewer.App/MainWindow.xaml.cs, src/Apps/PdfViewer.App.Tests/PdfViewer.App.Tests.csproj, src/Apps/PdfViewer.App.Tests/TempFiles.cs, src/Apps/PdfViewer.App.Tests/WindowPlacementTests.cs, src/Apps/PdfViewer.App.Tests/MainWindowViewModelTests.cs, .vscode/launch.json, CSI.Suite.sln, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- MainWindow disposes PdfViewerControl on Closed. Save writes Viewer.Save() bytes; markups stay session-only.
- Split uses the path passed to Load. Extract writes the current page through ExtractPages.
- A failed Open clears host document state because Load closes the current document before opening the next file.
