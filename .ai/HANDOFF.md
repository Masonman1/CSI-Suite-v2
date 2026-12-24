Success: Stamp load ignores completion after window close or after the user has moved on
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- StampSource remains the owner of stamp placement. SurfaceHostWindow still receives the finished StampSource or the existing fault-boundary catches on the UI thread.
- After a stamp load, the continuation returns without setting _stamp, switching tools, or writing Fault when the window has closed, or when the tool, tab, or in-flight tool switch changed since the load started.
- OnChooseStamp catches ObjectDisposedException after close so the async handler does not surface that fault.
