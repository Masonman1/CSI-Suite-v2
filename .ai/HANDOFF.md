Success: Add fixed spacing between page previews in the pages panel, both horizontally and vertically. The gap must be large enough for a future insertion line. Column reflow (1/2/3) continues to work. No change to ThumbnailQueue, the page renderer, view-state store, or markup tools.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/ThumbnailReflowHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/ThumbnailReflowTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/ThumbnailReflow.cs, src/Libs/PdfViewer/Surface/ThumbnailWrapPanel.cs
Deviation: none
Notes for next session:
- ThumbnailWrapPanel is the single apply point. It reads available width, App.ThumbGap, and ThumbnailReflow.Columns, capped by App.ThumbColumns.
- Thumbnail size stays App.ThumbWidth by App.ThumbHeight. App.ThumbGap is 16. The pages list stays virtualized.
- ThumbnailQueue, the page renderer, view-state store, and markup tools were not changed.
