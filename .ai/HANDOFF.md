Success: Split SurfacePropertyBar and remove the double refresh.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/SurfacePropertyView.cs
Deviation: none
Notes for next session:
- SurfacePropertyView owns every TryView* query. SurfacePropertyBar keeps control lookup, event wiring, Show, and the handlers that call SurfacePropertyCommit.
- SurfaceHostWindow constructs SurfacePropertyCommit, SurfacePropertyView, and SurfacePropertyBar. PersistAfterAsync is the single post-commit refresh.
- Invalid property-bar input still calls Show so the displayed values restore without a commit.
