Success: Fix Highlight text snap and free-line cursor.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer/HighlightCursor.cs, src/Libs/PdfViewer/HighlightSnap.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- One Highlight tool. A text drag stores one rectangle per line, the union of the glyph boxes on that line, and HighlightOverlay draws it behind the page. A free-line drag stores a thin stroke with empty Glyphs.
- The marker cursor is locked when a free-line drag starts and stays through pointer up, even near text. The I-beam is chosen only when the pointer is near text and no highlight drag is active.
- Color, opacity, select, move, resize, delete, zoom-lock, Stop, and Escape are unchanged. Edits use With and Replace.
