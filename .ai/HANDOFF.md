Success: Add multi-document tabs so each pane has its own tab strip.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App.Tests/ViewStateHostTests.cs, src/Libs/PdfViewer.Tests/DocumentDirtyTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/DocumentSessions.cs, src/Libs/PdfViewer/Surface/DocumentTab.cs, src/Libs/PdfViewer/Surface/DocumentTabStrip.cs, src/Libs/PdfViewer/Surface/MarkupLayer.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs
Deviation: none
Notes for next session:
- The host owns DocumentSessions. Each DocumentPane owns its tab strip, binding, and last view state per session.
- Opening a PDF adds a session and a tab on every pane; only the focused pane binds to the new document. Split keeps the existing pane binding and starts the new pane on the same document and page.
- Closing a tab unbinds that pane. The session closes only when no pane tab still references it. The last tab on the last pane leaves an empty page view.
