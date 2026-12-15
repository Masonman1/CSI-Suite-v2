Success: Place the Bluebeam-style navigation/view toolbar directly beneath the page canvas (right panel) in PdfViewerControl.
Files: src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Apps/PdfViewer.App/MainWindow.xaml, src/Apps/Playground.App/MainWindow.xaml, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The page box binds to PageNumber because CurrentPage already changes the page.
Notes for next session:
- The 15 navigation PNGs are Resource items in PdfViewer.csproj.
- PageNumber defaults to 1 and does not call ShowPage.
- Button clicks are empty. Host Status text is removed; the view-model property remains.
