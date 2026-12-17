Success: Fix highlight text finding and add a regression test for complex layouts.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer/HighlightSnap.cs, src/Libs/PdfViewer/PageFragments.cs
Deviation: none
Notes for next session:
- Text highlight bands are the PageFragment line boxes that intersect the drag. A fragment taller than twice the page's median line height has an empty line box and is ignored. Fragments share a line only when they overlap most of the shorter height and the horizontal gap is within six line heights. A drag that misses every line box stays a free-line stroke, drawn behind the page DrawingGroup.
- Crop reads the loaded Lxman document. The selection is top-left page DIPs. Intersecting paths and axis-aligned images are translated so the selection origin is the new media box. A rotated image on an unrotated page is omitted.
- Markup clicks and the select-tool band go through PageImageScale.ToPage. That space is the Lxman page at DipScale (96/72). PdfPageRenderer loads PDFium for page count, bookmarks, and saved bytes. PDFium still owns bookmarks, selection text, and page count. VectorPage.RenderToDrawing remains the only page display.
