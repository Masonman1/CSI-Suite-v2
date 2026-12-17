Success: Re-wire text extraction for highlight bands to Lxman.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/PageFragmentsTests.cs, src/Libs/PdfViewer/PageFragments.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: Highlight snap still reads PDFium character boxes because Lxman run rectangles do not match the existing ink-box tests.
Notes for next session:
- VectorPage.Fragments reads ExtractTextWithFragments from the loaded Lxman page. Bounds and line boxes are MapRectToImage at DipScale (96/72), top-left page coordinates. FontName is the BaseFont name.
- Highlight snap, cursor, and the markup overlay still use PageText.Chars. This packet does not paint under-text bands.
- PDFium still owns bookmarks, crop, selection text, and page count. VectorPage.RenderToDrawing remains the only page display.
