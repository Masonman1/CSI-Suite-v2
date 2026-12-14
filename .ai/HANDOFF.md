Success: Add extract page(s) to PdfViewerControl.
Files: src/Libs/PdfViewer/PdfPageExtractor.cs, src/Libs/PdfViewer/PdfPageSplitter.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfExtractTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Extraction uses the loaded file bytes and does not write the source file.
- Repeated page numbers stay in the given order.
- The path overload does not create parent directories.
