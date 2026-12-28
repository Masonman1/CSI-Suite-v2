Success: Add right-click ContextMenus for the commands that already have an owner.
Files: src/Libs/PdfViewer.Tests/BookmarkContextMenuTests.cs, src/Libs/PdfViewer.Tests/GestureContextMenuTests.cs, src/Libs/PdfViewer.Tests/ThumbnailContextMenuTests.cs, src/Libs/PdfViewer/Surface/CloudTool.cs, src/Libs/PdfViewer/Surface/GestureContextMenu.cs, src/Libs/PdfViewer/Surface/ISurfaceTool.cs, src/Libs/PdfViewer/Surface/NavigationContextMenu.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- PagesPanel owns thumbnail Go to page; SurfaceHostWindow.CreateBookmark owns Go to bookmark; SurfacePageView owns canvas Cancel/Finish.
- NavigationContextMenu builds the guarded Go to item; GestureContextMenu builds Cancel/Finish; owners attach and open the menus.
- CloudTool is the only ISurfaceTool that overrides Finish(); CanFinish is true only for freeform cloud vertices.
