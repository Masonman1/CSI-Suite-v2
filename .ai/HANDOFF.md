Success: Add line and rectangle markups to the PDF viewer.
Files: src/Libs/PdfViewer/PdfMarkup.cs, src/Libs/PdfViewer/MarkupStore.cs, src/Libs/PdfViewer/MarkupSession.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/MarkupSessionTests.cs, src/Libs/PdfViewer.Tests/MarkupTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Unloaded does not dispose PdfViewerControl; MainWindow disposes Viewer on Closed.
- MarkupStore is cleared on Load. Save, split, and extract do not write markups.
- OutlinePaneWidth, InitialWidth, and InitialHeight are public static fields so x:Static can read them.
