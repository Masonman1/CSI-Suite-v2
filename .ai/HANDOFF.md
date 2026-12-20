Success: Make Typewriter text visible while typing.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/SurfaceTextEditor.cs, src/Libs/PdfViewer/Surface/TypewriterMarkup.cs
Deviation: none
Notes for next session:
- An empty Typewriter editor is at least one line tall and wide enough for several characters.
- The in-place TextBox grows with typed characters and newlines so the caret stays visible.
- Enter newline, click-elsewhere commit-and-restart, Escape commit-and-select, empty discard, and ExitToIdle are unchanged.
