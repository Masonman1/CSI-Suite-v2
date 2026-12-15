Success: Split PdfViewerControl concerns.
Files: src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/PageRenderReady.cs, src/Libs/PdfViewer/ViewerKeys.cs, src/Libs/PdfViewer/OutlineTree.cs, src/Libs/PdfViewer/OutlineRename.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Render-ready state, key routing, and bookmark-tree helpers now live outside the control.
- Public surface is unchanged.
- PageImageScale still owns the settle timer. OutlineRename asks OutlineTree for the container.
