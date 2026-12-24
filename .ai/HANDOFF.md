Success: Dirty indicator on document tab
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/PdfViewer.Tests/DocumentDirtyTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/DocumentTabs.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DocumentSession is the only writer of IsDirty; MarkDirty and ClearDirty are private.
- The tab asterisk Visibility binds to that session’s IsDirty flag.
- Save and LoadAsync clear IsDirty; markup, page move, and page insert set it.
