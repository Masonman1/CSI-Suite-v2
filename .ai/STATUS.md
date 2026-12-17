Last completed: Restore crop and hit-testing on the Lxman path.
Next allowed: Consume PageFragment line boxes in the highlight path and retire PDFium character boxes from that path. Keep VectorPage.RenderToDrawing as the only page display.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupEditTests.cs, src/Libs/PdfViewer.Tests/PdfCropTests.cs, src/Libs/PdfViewer/PdfPageCropper.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: A rotated image on an unrotated page is omitted from the cropped page.
