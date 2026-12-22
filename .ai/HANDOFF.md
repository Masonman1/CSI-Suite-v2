Success: Make the Highlighter opacity box editable and commit like the other opacity boxes. Add the same overlaid grey “%” used on the fill-opacity boxes.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/HighlightPropertyBar.xaml, src/Libs/PdfViewer/Surface/SurfaceHighlightDefaults.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs
Deviation: none
Notes for next session:
- HighlightPropertyBar.OpacityBox uses the same FillGrid, FillOpacityBox style, and overlaid grey % as the fill-opacity boxes.
- SurfaceHighlightDefaults owns percent conversion; the box shows 0-100 and commit still stores and draws the 0-1 fraction.
- Other property bars, selection range, and persistence format are unchanged.
