Success: Extract the duplicated PDF load path into one owner.
Files: src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/PdfPageExtractor.cs, src/Libs/PdfViewer/PdfPageSplitter.cs, src/Libs/PdfViewer/PdfPageCropper.cs, src/Libs/PdfViewer/PdfOutlineWriter.cs, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- PdfMemDocument is the only production caller of FPDF_LoadMemDocument. The caller disposes it, and the pinned bytes stay until then.
- PdfPageSplitter still checks the file and creates the output folder before Open, so an unreadable PDF still creates that folder.
- "No document is open." lives on PdfPageRenderer.NoDocument. SplitByPage uses that message for a missing path and still splits an empty loaded PDF.
