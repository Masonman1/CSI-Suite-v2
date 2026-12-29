Success: Add Extract pages.
Files: src/Libs/PdfViewer.Tests/ExtractPagesTests.cs, src/Libs/PdfViewer.Tests/ThumbnailContextMenuTests.cs, src/Libs/PdfViewer/BookmarkDestinations.cs, src/Libs/PdfViewer/PdfPageImport.cs, src/Libs/PdfViewer/Surface/ChromeState.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/ExtractPagesDialog.cs, src/Libs/PdfViewer/Surface/ExtractPagesLaunch.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Tests were scoped to ExtractPagesTests, ThumbnailContextMenuTests, PagesPanelTests and PageReorderHostTests; there is no BookmarkDestinations test class; the pre-existing DocumentTabHostTests split-close failure is unrelated.
Notes for next session:
- ExtractPagesLaunch is the single command entry; PagesPanel.SelectedPages is the only thumbnail selection reader, and ExtractPagesDialog.DocumentOrder is the only dedupe-and-sort.
- DocumentSession.Extract maps visual pages through PageOrder, calls PdfPageImport.Copy, BookmarkDestinations.Subset, and ExtractMarkups, then WriteOutlineAndMarkup, which SaveAsync also uses.
- AssignTitle names the extracted tab; AssignPath clears that title so a later save uses the file name.
