Last completed: Restore zoom-tool +/- cursors and modifier-driven click zoom.
Next allowed: stay on main for the next packet; do not merge.
Files: src/Apps/Playground.App.Tests/CursorHostTests.cs, src/Libs/PdfViewer.Tests/CursorTests.cs, src/Libs/PdfViewer.Tests/ZoomModifierTests.cs, src/Libs/PdfViewer/Assets/Cursors/zoom.cur, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/ZoomTool.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were reduced to ZoomModifierTests and CursorTests; CursorHostTests was updated and build-checked, but not run; the unused zoom.cur was deleted and replaced by zoom-in.cur and zoom-out.cur; the pre-existing DocumentTabHostTests split-pane label failure is still there.
