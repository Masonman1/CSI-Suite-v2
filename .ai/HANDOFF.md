Success: Make the active split-view pane respond to every control, including bookmark selection in the left outline. Selecting a tab also selects the matching page in the outline. Add an “X” on each tab that closes the tab it belongs to and returns to single-page view.
Files: src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: PdfViewerControlTests was not in the file list; its close assertions were updated so closing the primary tab promotes the secondary pane.
Notes for next session:
- Bookmark selection calls GoToPage on the active pane. CurrentPage and Zoom stay on the primary pane.
- Clicking a tab selects the outline entry for that pane's page.
- Closing the primary tab copies the secondary page, zoom, and offsets onto the primary pane, then unsplits. Closing the secondary tab keeps the primary pane.
