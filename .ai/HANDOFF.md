Success: Collapse the three near-copy style commit methods in SurfacePropertyBar into a single owner that TextBox, Callout, and Typewriter all call, and collapse the duplicated fill-opacity validation into one shared check, with identical visible property-bar behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs
Deviation: none
Notes for next session:
- TextBox, Callout, and Typewriter style clicks persist through SurfacePropertyBar.CommitTextStyleAsync.
- Callout, RectCloud, and TextBox fill-opacity LostFocus persist through SurfacePropertyBar.CommitFillOpacity.
- PropertyBarColor, PropertyNumericEnter, PropertyTextSelect, PropertyBarAlign, and PropertyComboAlignment remain the shared owners.
