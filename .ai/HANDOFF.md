Success: Skip the property-bar rebuild on PageChanged when the active tool and selection did not change.
Files: src/Apps/Playground.App.Tests/PageChangePropertyBarHostTests.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- SurfacePropertyBar.OnLayoutChanged skips Show when the active tool and selection did not change.
- OnSelectionChanged uses that same skip because page attach fires SelectionChanged after PageChanged.
- Next and previous still ExitToIdle, so that real tool change still refreshes the property bar.
