Success: Stop rebuilding navigation chrome and property bars on pane focus changes when the focused document, tool, and selection did not change.
Files: AGENTS.md, ARCHITECTURE.md, src/Apps/Playground.App.Tests/PaneFocusChromeHostTests.cs, src/Libs/PdfViewer/Surface/DocumentTabStrip.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- FillNavigation runs only when the focused DocumentSession actually changed; SelectAsync finishing for the same session still syncs chrome.
- Clicking an unselected tab selects that session before the pane is activated.
- SurfacePropertyBar.Show is skipped on a pane switch when the active tool and selection did not change; open and close still refresh.
