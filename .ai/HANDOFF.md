Success: Add text markups to the PDF viewer.
Files: src/Libs/PdfViewer/TextMarkup.cs, src/Libs/PdfViewer/TextMarkupSession.cs, src/Libs/PdfViewer/TextMarkupLayout.cs, src/Libs/PdfViewer/TextMarkupEditor.cs, src/Libs/PdfViewer/MarkupStore.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/TextMarkupSessionTests.cs, src/Libs/PdfViewer.Tests/MarkupTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Unloaded does not dispose PdfViewerControl; MainWindow disposes Viewer on Closed.
- Load clears MarkupStore, including text. Save, split, and extract do not write markups.
- Text commits from the page editor on Enter or click-away. Escape drops uncommitted text and leaves the tool active.
