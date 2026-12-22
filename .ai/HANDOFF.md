Success: Fix Select, Highlight, and Strike-through so a drag covers only the characters the pointer actually passes over, not entire text lines outside the drag.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/PageFragments.cs, src/Libs/PdfViewer/Surface/BandTool.cs, src/Libs/PdfViewer/Surface/HighlightBand.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/TextSelection.cs
Deviation: none
Notes for next session:
- TextSelection.Selected is the drag-range owner; HighlightBand.Lines unions that same range into one band per line.
- Single-line range is the words between drag start and end; multi-line is partial start line, full middle lines, and partial end line.
- PageFragments.SameLine is the shared line-identity check for Select and highlight bands.
