Success: Make handle dragging resize markups for Line, Arrow, Rectangle, and Cloud.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CloudMarkup.cs, src/Libs/PdfViewer/Surface/HandleDrag.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectangleMarkup.cs, src/Libs/PdfViewer/Surface/SegmentMarkup.cs
Deviation: none
Notes for next session:
- HandleDrag owns starting, updating, and ending handle drags for Text Box, Callout, Line, Arrow, Rectangle, and Cloud.
- Line and Arrow endpoint drags keep the other endpoint fixed and redraw live; Cloud vertex drags keep the other vertices fixed.
- Rectangle hit-testing includes the full corner handle square, and Text Box and Callout handle dragging is unchanged.
