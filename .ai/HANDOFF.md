Success: StepPage exits to idle
Files: src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- StepPage calls ExitToIdle before it shows the page.
- Previous, next, and keyboard steps leave the active tool, commit any open editor, and clear the selection.
- Changing the focused pane still updates the page field, label, and buttons; bookmarks and typed page numbers still show that page.
