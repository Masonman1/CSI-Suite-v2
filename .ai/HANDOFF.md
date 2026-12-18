Success: Finish the text tools so typewriter, text box, and callout match the behavior already locked on the old path.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/SurfaceHostWindow.xaml, src/Apps/Playground.App/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App/SurfacePageView.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CalloutMarkup.cs, src/Libs/PdfViewer/Surface/CalloutTool.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceCallout.cs, src/Libs/PdfViewer/Surface/SurfaceCalloutDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceHandle.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/TextBoxMarkup.cs, src/Libs/PdfViewer/Surface/TextContent.cs
Deviation: none
Notes for next session:
- The rewrite lives only on rewrite/viewer-surface. PdfViewerControl and MarkupMode are unchanged.
- Fit box to text keeps the box origin, expands by the 6 px text padding on every side, and does not clamp to the page. Corner resize still changes the box afterward.
- Callout border, text, fill, and fill opacity are stored on that callout. The tool default fill stays transparent until the tool itself is edited. Typewriter has no thickness or opacity.
