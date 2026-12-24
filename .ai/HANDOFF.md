Success: Latest stamp pick wins when two loads overlap
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- StampSource remains the owner of stamp placement. SurfaceHostWindow still receives the finished StampSource or the existing fault-boundary catches on the UI thread.
- A new stamp pick or import increments the in-flight load id. A finished load is discarded when that id is no longer current, or when the window has closed, or when the tool, tab, or in-flight tool switch changed since the load started.
- Late results after window close, tool switch, or tab switch continue to be discarded. The latest pick is the one applied.
