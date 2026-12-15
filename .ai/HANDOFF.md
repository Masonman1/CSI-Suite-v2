Success: Create the `refactor/tool-strategy` branch. Introduce `IPointerTool` and the first three concrete tools (`PanTool`, `SelectTool`, `ZoomTool`). `PdfViewerControl` holds one current tool and forwards pointer and wheel events to it. Observable behavior is unchanged.
Files: src/Libs/PdfViewer/IPointerTool.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/ZoomTool.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- A null current tool is Select Text. Text highlight, the IBeam cursor, and copy stay on the control.
- Cursor assignment, continuous scroll, and EndPan history stay on the control.
- The Pan button still toggles with Select.
