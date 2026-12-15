Success: Make the active split-view pane respond to every control, including bookmark selection in the left outline. Add an “X” on each split tab that closes the split and returns to single-page view.
Files: src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Bookmark selection calls GoToPage on the active pane. CurrentPage and Zoom stay on the primary pane.
- Each split tab shows a local-template X that calls Unsplit. The X is collapsed in single-page view.
- Unsplit keeps the primary page, zoom, and scroll offsets. The secondary pane collapses.
