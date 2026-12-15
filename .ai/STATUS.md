Last completed: Make the active split-view pane respond to every control, including bookmark selection in the left outline. Selecting a tab also selects the matching page in the outline. Add an “X” on each tab that closes the tab it belongs to and returns to single-page view.
Next allowed: Leave PageNumber as a stub. It stores the textbox value and does not call ShowPage.
Files: src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: PdfViewerControlTests was not in the file list; its close assertions were updated so closing the primary tab promotes the secondary pane.
