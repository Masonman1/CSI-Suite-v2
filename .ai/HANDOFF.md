Success: On `refactor/tool-strategy`, clear the remaining low-confidence findings from the last architecture scan. One concern per file, no dual path, no copied helper, no thin wrappers. Observable behavior is unchanged.
Files: src/Libs/PdfViewer/PanDrag.cs, src/Libs/PdfViewer/ViewState.cs, src/Libs/PdfViewer/PagePane.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/ViewHistory.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/ContinuousScrollTool.cs, src/Libs/PdfViewer/PointerGate.cs, src/Libs/PdfViewer/PageOverlay.cs, src/Libs/PdfViewer/PageSpace.cs, src/Libs/PdfViewer/CropOverlay.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/BandOverlay.cs, src/Libs/PdfViewer/TextHighlightOverlay.cs, src/Libs/PdfViewer/SelectTextTool.cs, src/Libs/PdfViewer/ToolCursor.cs, src/Libs/PdfViewer/ZoomTool.cs, src/Libs/PdfViewer/ClipboardText.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Pan gesture state lives in PanDrag. PanTool is the only caller.
- Travel and Restore paint through SetZoom and GoToPage stored on the pane. GoToPage only remembers and shows.
- PointerGate handles primary markup, then primary crop, then the current tool. A primary page change closes the editor and cancels crop and markup drafts in ShowPage.
