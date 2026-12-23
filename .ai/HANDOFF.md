Success: Make single-page position changes go through SetPosition only.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/DocumentViewStoreTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentViewState.cs
Deviation: none
Notes for next session:
- PresentSingle calls DocumentPane.SetPosition; it does not write DocumentViewState directly.
- DocumentViewState.Write stores the per-page bag only; Position changes go through SetPosition.
- FitWidth, ShowFitted, ZoomSingle, OnViewChanged, and Remember set Position once through SetPosition, then Write the bag.
