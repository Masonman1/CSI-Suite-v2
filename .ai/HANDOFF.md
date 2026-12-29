Success: Make the four base modes sticky and limit special cursors to the document viewer panes.
Files: src/Libs/PdfViewer.Tests/StickyBaseModeTests.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/ToolStripHighlight.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/ToolSwitchSnapshot.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were reduced to StickyBaseModeTests and ToolSwitchTests; DocumentOpenSave.OpenSessionAsync now calls ExitToIdle instead of re-switching to the current kind on open, so opening a document never changes the base mode; the pre-existing DocumentTabHostTests split-pane label failure remains.
Notes for next session:
- ToolSwitch._base is the durable base mode; Kind is derived as _active?.Kind ?? _base, and only a user base-mode click or startup Select writes _base.
- ToolStripHighlight reads Base so the selected base button stays grey while a markup tool is active; SurfacePageView.UpdateCursor remains the single special-cursor apply point.
- DocumentOpenSave.OpenSessionAsync calls ExitToIdle when idle and does not SwitchAsync a base kind, so open and crop never change the base mode.
