Success: Add a small, separate host window (or page) that displays a DocumentSession / PageSurface, lets the user open a PDF, create rectangles, select them, and move them. This is only so the new path can be exercised visually.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/MainWindow.xaml, src/Apps/Playground.App/MainWindow.xaml.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App/SurfacePageView.cs, src/Libs/PdfViewer/PdfViewer.csproj
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface.
- PdfViewerControl and MarkupMode are unchanged. Playground still starts on the existing viewer; Surface opens a separate window.
- The host draws Content, Markup, Overlay, and Adorners from PageSurface.Transform. Pointer, wheel, and pan call PageSurface only.
