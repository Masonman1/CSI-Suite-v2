Success: Playground.App opens and runs entirely on DocumentSession / PageSurface. The old viewer control is no longer shown or started from Playground.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/MainWindowCloseTests.cs, src/Apps/Playground.App.Tests/MainWindowViewModelTests.cs, src/Apps/Playground.App.Tests/Playground.App.Tests.csproj, src/Apps/Playground.App.Tests/SurfaceHostCloseTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/App.xaml.cs, src/Apps/Playground.App/MainWindow.xaml, src/Apps/Playground.App/MainWindow.xaml.cs, src/Apps/Playground.App/MainWindowViewModel.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface. PdfViewerControl and MarkupMode stay in the tree for PdfViewer.App.
- Playground starts SurfaceHostWindow. sample.pdf loads through DocumentSession. Window placement is saved from that window.
- PdfViewer.App still constructs the old control. Do not merge this branch.
