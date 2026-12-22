Success: Isolate RectCloudPropertyBar, ShapePropertyBar, StrikePropertyBar, and HighlightPropertyBar so each owns its own control creation, bindings, and event handlers.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/HighlightPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/PropertyBarColor.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/ShapePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/StrikePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml.cs
Deviation: none
Notes for next session:
- Highlight, Strike, Shape, and RectCloud bars own named controls, Show, color palettes, numeric Enter, and UI handlers.
- SurfacePropertyBar still owns bar visibility, SurfacePropertyView, SurfacePropertyCommit, persist-then-Show timing, and Callout FindName wiring.
- PropertyBarColor.Open is the shared palette-open owner. CalloutPropertyBar still uses FindName from SurfacePropertyBar.
