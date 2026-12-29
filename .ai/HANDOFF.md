Success: Restore highlight-behind-text in single-page and continuous modes.
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer.Tests/HighlightBehindTextTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were reduced to HighlightBehindTextTests and SurfaceTests; DocumentSession.cs and the DocumentPaneLayout.Dispose Reset were also touched; the pre-existing DocumentTabHostTests split-pane label failure is still there.
Notes for next session:
- MarkupLayer remains the Highlights/Marks owner and PageText remains the text-overdraw owner; continuous highlight supply is DocumentPane.SupplyContinuousTextAsync.
- DocumentSession.OnMarkupChanged raises MarkupChanged with the page captured at Watch; DocumentPane filters with HasHighlight.
- Pre-existing failure: DocumentTabHostTests.Closing_the_active_non_last_tab_in_a_focused_split_pane_shows_the_remaining_tab expects '/ 2' and gets '/ 1'.
