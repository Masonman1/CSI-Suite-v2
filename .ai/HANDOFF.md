Success: Isolate CalloutPropertyBar so it owns its own control creation, bindings, and event handlers.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs
Deviation: none
Notes for next session:
- CalloutPropertyBar owns named controls, Show, color palettes, numeric Enter, and UI handlers.
- SurfacePropertyBar still owns bar visibility, SurfacePropertyView, SurfacePropertyCommit, and persist-then-Show timing.
- PropertyBarColor, PropertyNumericEnter, PropertyTextSelect, PropertyBarAlign, and PropertyComboAlignment are the shared owners.
