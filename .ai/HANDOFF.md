Success: ChromeNavigationSync owns the refresh decision
Files: src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ChromeNavigationSync is the only writer of Refreshing.
- SurfaceHostWindow reports refresh start and finish through BeginRefresh and EndRefresh.
- Page-field and bookmark events still ignore input during refresh; focused-pane sync, bookmark selection, and typed page numbers still work.
