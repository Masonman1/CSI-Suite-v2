Success: Remove the implicit dependency on host-level App.* theme keys from the PdfViewer library.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ViewerThemeTests.cs, src/Libs/PdfViewer/MarkupPropertyBar.xaml, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/ViewerTheme.cs
Deviation: none
Notes for next session:
- PdfViewerControl and MarkupPropertyBar merge ViewerTheme. That dictionary is the only library call to ThemeManager.Apply.
- App.* keys in those two XAML files are the Common.UI theme keys. Do not copy Theme.xaml into PdfViewer and do not load it by pack URI.
- Host windows still call ThemeManager.Apply for their own chrome. The viewer does not depend on that merge.
