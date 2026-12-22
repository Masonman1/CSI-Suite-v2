Success: Isolate TextBoxPropertyBar so it owns its own control creation, bindings, and event handlers.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/PropertyBarAlign.cs, src/Libs/PdfViewer/Surface/PropertyComboAlignment.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs
Deviation: none
Notes for next session:
- TextBoxPropertyBar owns named controls, Show, color palettes, numeric Enter, and UI handlers. FontBox stays unwired.
- SurfacePropertyBar still owns bar visibility, SurfacePropertyView, SurfacePropertyCommit, and persist-then-Show timing.
- PropertyBarColor.Show, PropertyNumericEnter.Attach, PropertyComboAlignment, and PropertyBarAlign are the shared owners. Other property bars still use FindName from SurfacePropertyBar.
