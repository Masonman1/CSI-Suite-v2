Last completed: Close the remaining dual path on `refactor/tool-strategy`. Crop and markup pointer handling has one owner. The control no longer checks the same conditions in two places or runs a parallel path. Observable behavior is unchanged.
Next allowed: Leave rendering, outline, and the CurrentPage/Zoom contract unchanged.
Files: src/Libs/PdfViewer/PointerGate.cs, src/Libs/PdfViewer/PointerTool.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/SelectTextTool.cs, src/Libs/PdfViewer/ZoomTool.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
