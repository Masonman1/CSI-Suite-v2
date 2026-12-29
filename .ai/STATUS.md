Last completed: Restore highlight-behind-text in single-page and continuous modes.
Next allowed: stay on main for the next packet; do not merge.
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer.Tests/HighlightBehindTextTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were reduced to HighlightBehindTextTests and SurfaceTests; DocumentSession.cs and the DocumentPaneLayout.Dispose Reset were also touched; the pre-existing DocumentTabHostTests split-pane label failure is still there.
