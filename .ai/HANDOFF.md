Success: Thin PdfViewerControl so it is only the host.
Files: src/Libs/PdfViewer/CropMode.cs, src/Libs/PdfViewer/OutlineHit.cs, src/Libs/PdfViewer/OutlineDrag.cs, src/Libs/PdfViewer/OutlineMenus.cs, src/Libs/PdfViewer/OutlineRename.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CropMode calls CropSession and is the only CropOverlay apply point.
- Outline drag calls PdfBookmarkEdits.CanReparent; mutations go through the control edit methods.
- CreateCroppedPdf is internal.
