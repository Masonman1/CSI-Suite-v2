Success: Close the remaining dual path on `refactor/tool-strategy`. Crop and markup pointer handling has one owner. The control no longer checks the same conditions in two places or runs a parallel path. Observable behavior is unchanged.
Files: src/Libs/PdfViewer/PointerGate.cs, src/Libs/PdfViewer/PointerTool.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/SelectTextTool.cs, src/Libs/PdfViewer/ZoomTool.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- PointerGate is the only owner that decides whether crop or markup takes a pointer event. ToolHandles is gone.
- Pointer down is claimed by an active crop or markup on the primary pane. Move and up reach the current tool first, and crop or markup run only when that event stays unhandled.
- Lost capture goes through PointerGate and ends a primary markup or crop drag after the current tool.
