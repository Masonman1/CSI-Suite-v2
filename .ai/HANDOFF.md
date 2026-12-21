Success: Persistence for the locked markup properties.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/StrokeMarkup.cs, src/Libs/PdfViewer/Surface/SurfaceCalloutDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceHighlightDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceStroke.cs, src/Libs/PdfViewer/Surface/SurfaceText.cs, src/Libs/PdfViewer/Surface/SurfaceTextDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceValue.cs
Deviation: none
Notes for next session:
- SurfaceValue owns load, fallback, and save-if-missing for color, double, bool, and string. Keys stay Surface.{Kind}.{Name}.
- Text Box, Typewriter, and Callout still share Surface.TextBox.* style keys. Text Box fill uses Surface.TextBox.FillColor and FillOpacity.
- Line, Arrow, and Strike-through persist Color and Thickness only. Stamp stays empty. Draw and UI are unchanged.
