Success: Add bookmark editing to PdfViewerControl.
Files: src/Libs/PdfViewer/PdfBookmarkEdits.cs, src/Libs/PdfViewer/PdfOutlineWriter.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfBookmarkTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- The bookmark tree is the working copy after Load. Save returns new bytes and does not change the loaded file or the viewer.
- A null page is written with no destination. Reparent appends as the last child and cannot move a node under its descendant.
- The outline column stays collapsed when the tree is empty.
