Last completed: Re-wire text extraction for highlight bands to Lxman.
Next allowed: Consume PageFragment line boxes in the highlight path and retire PDFium character boxes from that path. Keep VectorPage.RenderToDrawing as the only page display.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/PageFragmentsTests.cs, src/Libs/PdfViewer/PageFragments.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: Highlight snap still reads PDFium character boxes because Lxman run rectangles do not match the existing ink-box tests.
