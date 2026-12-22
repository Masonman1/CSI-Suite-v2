Success: Isolate TypewriterPropertyBar so it owns its own control creation, bindings, and event handlers.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/PropertyBarColor.cs, src/Libs/PdfViewer/Surface/PropertyNumericEnter.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml.cs
Deviation: none
Notes for next session:
- TypewriterPropertyBar owns named controls, Show, color palette, numeric Enter, and UI handlers. FontBox stays unwired.
- SurfacePropertyBar still owns bar visibility, SurfacePropertyView, SurfacePropertyCommit, and persist-then-Show timing.
- PropertyBarColor.Show and PropertyNumericEnter.Attach are the shared owners. Other property bars still use FindName from SurfacePropertyBar.
