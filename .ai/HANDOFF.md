Success: The host window matches a typical PDF editor shell. Document stays in the center. Tools and navigation move out of the stacked button rows.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/SurfacePointerTool.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolKind.cs
Deviation: none
Notes for next session:
- ShowPage is still the page apply point. It calls EnsureRendered only for the page being shown. Thumbnails share that page drawing and do not render ahead.
- Zoom, pan, and fit width go through SurfacePageView and only change PageSurface.Transform. Select and Hand store no property defaults.
- This work is only on rewrite/viewer-surface. Do not merge it and do not open a pull request.
