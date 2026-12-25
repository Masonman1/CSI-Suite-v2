Success: SurfaceHostWindow owns the Fault surface and is the only writer of Fault.Text
Files: src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Apps/Playground.App.Tests/FaultSurfaceHostTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- SurfaceHostWindow.Report is the only writer of Fault.Text, including clears via Report(string.Empty).
- DocumentOpenSave reports open and save faults and clears through Report and does not hold the Fault TextBlock.
- Layout, pane, tools, pages panel, and thumbnails continue to report through Report.
