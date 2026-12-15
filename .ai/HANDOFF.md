Success: Clean the remaining small architecture findings.
Files: src/Libs/PdfViewer/CropOverlay.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/OutlineMenus.cs, src/Apps/Playground.App/MainWindow.xaml, src/Apps/Playground.App/MainWindow.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewer.Tests.csproj, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/OutlineMenusTests.cs, src/Libs/PdfViewer.Tests/sample.pdf, src/Libs/Common.Core.Tests/Common.Core.Tests.csproj, src/Libs/Common.Core.Tests/UIPersistenceTests.cs, src/Libs/Common.UI.Tests/Common.UI.Tests.csproj, src/Libs/Common.UI.Tests/ThemeManagerTests.cs, src/Libs/Common.UI.Tests/RelayCommandTests.cs, src/Apps/Playground.App.Tests/Playground.App.Tests.csproj, src/Apps/Playground.App.Tests/MainWindowViewModelTests.cs, CSI.Suite.sln, .gitattributes, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: x:Static cannot resolve const or internal members, so the outline width and window size are public static readonly fields.
Notes for next session:
- Unloaded does not dispose PdfViewerControl; MainWindow disposes Viewer on Closed.
- PdfViewer.Tests owns sample.pdf and does not link the Playground copy.
- OutlinePaneWidth, InitialWidth, and InitialHeight are public static fields so x:Static can read them.
