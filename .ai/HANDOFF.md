Success: Remove the thin PersistAsync pass-through on SurfacePropertyBar.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs
Deviation: none
Notes for next session:
- SurfacePropertyBar handlers call the persist function directly. PersistAfterAsync on SurfaceHostWindow remains the single post-commit refresh.
- SurfaceHostWindow still constructs SurfacePropertyCommit, SurfacePropertyView, and SurfacePropertyBar, and still passes PersistAsync into the bar.
- Invalid property-bar input still calls Show so the displayed values restore without a commit.
