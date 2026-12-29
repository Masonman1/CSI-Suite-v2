Last completed: Make the four base modes sticky and limit special cursors to viewer panes.
Next allowed: stay on main for the next packet; do not merge.
Files: src/Libs/PdfViewer.Tests/StickyBaseModeTests.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/ToolStripHighlight.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/ToolSwitchSnapshot.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were reduced to StickyBaseModeTests and ToolSwitchTests; DocumentOpenSave.OpenSessionAsync now calls ExitToIdle instead of re-switching to the current kind on open, so opening a document never changes the base mode; the pre-existing DocumentTabHostTests split-pane label failure remains.
