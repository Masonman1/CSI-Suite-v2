Success: Cleanup: remove the old PDFium raster path.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/PdfCropTests.cs, src/Libs/PdfViewer.Tests/PdfPageRendererTests.cs, src/Libs/PdfViewer/PdfPageClip.cs, src/Libs/PdfViewer/PdfPageImage.cs, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfPageSize.cs
Deviation: none
Notes for next session:
- Crop reads the loaded Lxman document. The selection is top-left page DIPs. Intersecting paths and axis-aligned images are translated so the selection origin is the new media box. A rotated image on an unrotated page is omitted.
- Markup clicks and the select-tool band go through PageImageScale.ToPage. That space is the Lxman page at DipScale (96/72).
- PdfPageRenderer loads the PDFium document for page count, bookmarks, and saved bytes. It does not rasterize. PDFium still owns bookmarks, selection text, page count, and highlight character boxes. VectorPage.RenderToDrawing remains the only page display.
