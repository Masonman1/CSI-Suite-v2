Last completed: Create the `refactor/tool-strategy` branch. Introduce `IPointerTool` and the first three concrete tools (`PanTool`, `SelectTool`, `ZoomTool`). `PdfViewerControl` holds one current tool and forwards pointer and wheel events to it. Observable behavior is unchanged.
Next allowed: Leave rendering, crop, markup, outline, split layout, and the CurrentPage/Zoom contract unchanged.
Files: src/Libs/PdfViewer/IPointerTool.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/ZoomTool.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
