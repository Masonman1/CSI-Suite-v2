Success: Report failures from discarded background tasks
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/BackgroundTaskFaultTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DocumentPane.ReportBackground observes discarded clip-render and text-supply tasks and sends unexpected faults to DocumentPane.Report.
- SurfaceHostWindow.ReportBand observes discarded AttachBandAsync and reports through ShowFault.
- Cancellation stays silent; SurfaceHostWindow wires each pane Report to the existing Fault text path.
