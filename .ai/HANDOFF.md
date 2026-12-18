Success: Retire PDFium character boxes for text selection
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer/HighlightSnap.cs, src/Libs/PdfViewer/PageText.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/SelectTextTool.cs
Deviation: none
Notes for next session:
- SelectTextTool reads VectorPage.Fragments and paints HighlightSnap bands for the fragments the drag intersects. Copy appends those fragments' text in order.
- PageText and FPDFTextGetCharBox are gone. Highlight word boxes still come from the same fragments through PageWords.
- VectorPage.RenderToDrawing remains the only page image.
