Success: Add stamp markups to the PDF viewer.
Files: src/Libs/PdfViewer/PagePoint.cs, src/Libs/PdfViewer/StampMarkup.cs, src/Libs/PdfViewer/StampMarkupSession.cs, src/Libs/PdfViewer/StampMarkupLayout.cs, src/Libs/PdfViewer/MarkupStore.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/MarkupSession.cs, src/Libs/PdfViewer/TextMarkupSession.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/StampMarkupSessionTests.cs, src/Libs/PdfViewer.Tests/MarkupTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Unloaded does not dispose PdfViewerControl; MainWindow disposes Viewer on Closed.
- Load clears MarkupStore, including stamps. Save, split, and extract do not write markups.
- Click stores scale 1 at the press point. Drag keeps that point and sets scale to the pointer distance.
