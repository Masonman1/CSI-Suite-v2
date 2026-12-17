Success: Add word-level highlight and improve vertical centering.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer/HighlightSnap.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- Text highlight bands are the PageFragment word boxes that intersect the drag, joined into one band per line from the first hit word to the last. OnXHeight shifts that band down by a quarter of its height. A drag that misses every word box stays a free-line stroke, drawn behind the page DrawingGroup.
- Crop reads the loaded Lxman document. The selection is top-left page DIPs. Intersecting paths and axis-aligned images are translated so the selection origin is the new media box. A rotated image on an unrotated page is omitted.
- Markup clicks and the select-tool band go through PageImageScale.ToPage. That space is the Lxman page at DipScale (96/72). PdfPageRenderer loads PDFium for page count, bookmarks, and saved bytes. PDFium still owns bookmarks, selection text, and page count. VectorPage.RenderToDrawing remains the only page display.
