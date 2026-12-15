Success: Fix the split-view splitter so each pane keeps its page correctly scaled and positioned. Add a tab to each viewport that shows the page name; clicking a tab makes that viewport active.
Files: src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, src/Libs/PdfViewer.Tests/PdfBookmarkTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CurrentPage and Zoom stay on the primary pane. A tab click or input inside a viewport sets the active pane for toolbar actions.
- The view splitter uses PreviousAndNext. A viewport size change re-applies that pane's zoom and restores its scroll offsets.
- Tab text is the first non-blank bookmark title for the page, otherwise "Page N". The secondary tab collapses with the secondary pane.
