Last completed: Wire the 15 navigation/view toolbar buttons to real behavior. Split creates independent page viewports of the same document. One Full Page fits the page. Scrolling Pages enables Word-style continuous scroll. Page and view-history buttons use existing or minimal new state. No new visual changes.
Next allowed: Leave PageNumber as a stub. It stores the textbox value and does not call ShowPage.
Files: src/Libs/PdfViewer/PagePane.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Navigation separators bind App.Foreground with DynamicResource so the control can load in library tests.
