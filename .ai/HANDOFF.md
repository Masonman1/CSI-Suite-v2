Success: App shell cleanup.
Files: src/Libs/Common.Core/WindowPlacement.cs, src/Libs/Common.Core/WindowSize.cs, src/Libs/Common.Core.Tests/WindowPlacementTests.cs, src/Libs/Common.UI/WindowSize.cs, src/Libs/PdfViewer/PdfTargetName.cs, src/Libs/PdfViewer.Tests/PdfTargetNameTests.cs, src/Apps/PdfViewer.App/MainWindow.xaml, src/Apps/PdfViewer.App/MainWindow.xaml.cs, src/Apps/PdfViewer.App/WindowPlacement.cs, src/Apps/PdfViewer.App.Tests/WindowPlacementTests.cs, src/Apps/Playground.App/MainWindow.xaml, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: WindowSize moved to Common.Core so WindowPlacement can keep that default without a WPF reference.
Notes for next session:
- Window placement lives in Common.
- Filename logic is no longer in the code-behind.
- Shell is thin.
