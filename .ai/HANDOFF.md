Success: Make the window-close sequence local so that no listener receives events after it has been unsubscribed and CloseSplit/FinishRemaining do not depend on subscription order.
Files: src/Apps/Playground.App.Tests/SplitterHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Window close unsubscribes ToolAttacher, ToolStripHighlight, SurfacePropertyBar, ChromeState, ToolSwitch, and SurfaceHostWindow layout listeners before CloseSplit or FinishRemaining.
- Layout disposal and session finish run after those listeners are detached.
- Unsplit, tab close, and successful open paths are unchanged.
