Success: Finish moving pointer behavior into tools on `refactor/tool-strategy`. Rubber-band, text highlight, and magnifier cursors live with the tool that owns them. Add `SelectTextTool` and `ContinuousScrollTool`. Wheel-zoom and cursor choice no longer special-case inside the control. Observable behavior is unchanged.
Files: src/Libs/PdfViewer/IPointerTool.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/SelectTool.cs, src/Libs/PdfViewer/SelectTextTool.cs, src/Libs/PdfViewer/ZoomTool.cs, src/Libs/PdfViewer/ContinuousScrollTool.cs, src/Libs/PdfViewer/BandOverlay.cs, src/Libs/PdfViewer/TextHighlightOverlay.cs, src/Libs/PdfViewer/PageSpace.cs, src/Libs/PdfViewer/PagePane.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: PagePane.ReleaseCapture replaces the control helper so select and text do not copy capture release.
Notes for next session:
- The current tool is never null. Select Text is SelectTextTool.
- Continuous scroll stays beside the current tool. The tool cursor wins; a continuous pane shows the hand only when that cursor does not apply.
- ApplyPointer is the only cursor assignment. WheelZoom on the control is the only wheel-zoom implementation.
