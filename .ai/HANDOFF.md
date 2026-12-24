Success: Single fault-reporting helper for discarded background tasks
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/Common.UI.Tests/DiscardedTaskFaultTests.cs, src/Libs/Common.UI/DiscardedTaskFault.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DiscardedTaskFault.Observe is the only discarded-task reporter; DocumentPane and SurfaceHostWindow both call it.
- The helper skips cancellation, unwraps with GetBaseException, and posts the message on the UI thread.
- Clip rendering, text supply, and band attachment remain the owners of those tasks.
