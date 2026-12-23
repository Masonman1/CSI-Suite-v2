Success: Replace the custom pages-panel layout and reflow with an ItemsControl (or ListBox) plus WrapPanel.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/PageReorderHostTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App.Tests/ThumbnailReflowHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/ThumbnailReflowTests.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/ThumbnailInsert.cs, src/Libs/PdfViewer/Surface/ThumbnailReflow.cs, src/Libs/PdfViewer/Surface/ThumbnailWrapLayout.cs, src/Libs/PdfViewer/Surface/ThumbnailWrapPanel.cs
Deviation: none
Notes for next session:
- PageList stays a ListBox; its ItemsPanel is a centered WrapPanel that reflows thumbnails to 1/2/3 columns, with item and wrap margins keeping the 16 px insertion gap.
- PagesPanel reads live WrapPanel geometry through ThumbnailWrapLayout and still asks DocumentSession to move or insert pages.
- Thumbnail snapshots, page-order ownership, label renumbering, and bookmark destination updates stay with ThumbnailList, PageOrder, and DocumentSession.
