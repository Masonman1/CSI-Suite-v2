Success: Add a minimal PDF viewer control and host it in Playground.
Files: CSI.Suite.sln, .gitattributes, .vscode/launch.json, src/Apps/Playground.App/Playground.App.csproj, src/Apps/Playground.App/MainWindow.xaml, src/Apps/Playground.App/MainWindow.xaml.cs, src/Apps/Playground.App/sample.pdf, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewer.Tests.csproj, src/Libs/PdfViewer.Tests/PdfPageRendererTests.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: sample.pdf is marked binary in .gitattributes so autocrlf does not rewrite its xref offsets.
Notes for next session:
- PdfViewerControl is the only public type. PdfPageRenderer owns the PDFium document.
- CurrentPage is 1-based. Zoom 1 is 96 DPI. Render flags omit annotations.
- Playground loads sample.pdf from the app base directory. Playground.App and the test project use win-x64 so pdfium.dll is copied.
