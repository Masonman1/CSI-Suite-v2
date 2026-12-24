Success: Stamp-load sequencing moves out of SurfaceHostWindow
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/StampLoadSequence.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- StampLoadSequence owns the stamp-load generation counter and the decision to apply or discard a finished load.
- SurfaceHostWindow calls StampLoadSequence and no longer keeps _stampLoad or StampLoadAbandoned.
- Close, tool switch, tab switch, and a newer pick still discard a late stamp load; the latest pick still wins.
