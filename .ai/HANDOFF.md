Success: The surface host can move between pages, and DocumentSession.Save writes the current markups back into the PDF.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/PdfMarkupFile.cs, src/Libs/PdfViewer/PdfPayload.cs, src/Libs/PdfViewer/Surface/CalloutMarkup.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/TextBoxMarkup.cs, src/Libs/PdfViewer/Surface/TypewriterMarkup.cs, src/Libs/PdfViewer/VectorPage.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface. PdfViewerControl and MarkupMode are unchanged.
- Page numbers are 1-based. DocumentSession.Page returns that page's surface. Page 1 uses DocumentSession.Markup, and each later page has its own MarkupLayer.
- Surface markups round-trip in the CSISurface catalog entry. Save also rewrites the current bookmarks with PdfOutlineWriter. Zoom and pan stay with each page.
