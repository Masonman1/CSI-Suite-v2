Success: Restore zoom-tool +/- cursors and modifier-driven click zoom.
Files: src/Apps/Playground.App.Tests/CursorHostTests.cs, src/Libs/PdfViewer.Tests/CursorTests.cs, src/Libs/PdfViewer.Tests/ZoomModifierTests.cs, src/Libs/PdfViewer/Assets/Cursors/zoom.cur, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/ZoomTool.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were reduced to ZoomModifierTests and CursorTests; CursorHostTests was updated and build-checked, but not run; the unused zoom.cur was deleted and replaced by zoom-in.cur and zoom-out.cur; the pre-existing DocumentTabHostTests split-pane label failure is still there.
Notes for next session:
- ZoomTool owns zoom-in.cur and zoom-out.cur; SurfacePageView.UpdateCursor is the single apply point and reads the view's ModifierKeys value.
- Window PreviewKeyDown/Up updates that ModifierKeys value; SetZoomTool seeds it from Keyboard.Modifiers and clears it when zoom mode turns off, on lost keyboard focus, or on window deactivation.
- Pre-existing failure: DocumentTabHostTests.Closing_the_active_non_last_tab_in_a_focused_split_pane_shows_the_remaining_tab expects '/ 2' and gets '/ 1'.
