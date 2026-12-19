Success: Opening a large PDF shows page 1 after that page is drawn. No other page surface and no other thumbnail is built during open.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/PdfOutline.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Load opens the PDF once, reads bookmarks from that document, stores the page count, and creates only page 1. Asking for a later page creates and renders that page.
- Markup for a page that has not been shown is held until that page is created. Save writes shown pages from their layers and unshown pages from that held markup.
- The page list is virtualized. A thumbnail is rendered at thumbnail size only when that row is realized. This work stays on rewrite/viewer-surface. Do not merge and do not open a pull request.
