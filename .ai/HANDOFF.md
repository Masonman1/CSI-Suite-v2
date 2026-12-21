Success: Fix the four findings from the property-bar packet.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.Core/UIPersistence.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CalloutMarkup.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs, src/Libs/PdfViewer/Surface/SurfaceTextEditor.cs, src/Libs/PdfViewer/Surface/TextEditAdorner.cs
Deviation: none
Notes for next session:
- Callout and Text Box live editors share the transparent background path. Boxed editors stay open while the property bar is used.
- SurfacePropertyBar owns property-bar visibility. SurfacePropertyCommit owns property commits. SurfaceHostWindow only constructs them.
- UIPersistence is the single owner of the settings-file IOException retry. A successful first Load or Save is unchanged.
