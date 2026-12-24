Success: Stamp file IO and PDF parsing run off the UI thread
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/PropertyBarVisualTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- StampSource remains the owner of stamp placement. SurfaceHostWindow runs file read and StampSource.From/Import on its stamp StaScheduler.
- The UI thread receives the finished StampSource or the existing fault-boundary catches. StampAppearance.Read still writes a temp PDF while parsing off the UI thread.
- ChooseStamp test helpers wait until the stamp tool is active or Fault is set, because parse now completes after the click returns.
