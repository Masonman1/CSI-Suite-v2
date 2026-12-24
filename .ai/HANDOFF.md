Success: Hide and release continuous visuals when the active continuous tab is closed
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/ContinuousPages.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- DocumentPane.ShowSinglePageSurface is the hide path; DropTab and Forget call it before unbinding the showing session.
- ContinuousPages.Hide ClearClips realized visuals, then clears ItemsSource.
- Closing the active continuous tab hides the continuous view; a remaining tab is selected afterward, or the pane is left empty.
