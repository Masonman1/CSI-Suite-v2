Success: Restore crop and hit-testing on the Lxman path.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupEditTests.cs, src/Libs/PdfViewer.Tests/PdfCropTests.cs, src/Libs/PdfViewer/PdfPageCropper.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: A rotated image on an unrotated page is omitted from the cropped page.
Notes for next session:
- Crop reads the loaded Lxman document. The selection is top-left page DIPs. Intersecting paths and axis-aligned images are translated so the selection origin is the new media box.
- Markup clicks and the select-tool band go through PageImageScale.ToPage. That space is the Lxman page at DipScale (96/72).
- PDFium still owns bookmarks, selection text, page count, and highlight character boxes. VectorPage.RenderToDrawing remains the only page display.
