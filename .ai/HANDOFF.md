Success: Split mixed concerns in the PDF library.
Files: src/Libs/PdfViewer/PdfTokenReader.cs, src/Libs/PdfViewer/PdfCrossReference.cs, src/Libs/PdfViewer/PdfPageTree.cs, src/Libs/PdfViewer/PdfOutlineWriter.cs, src/Libs/PdfViewer/PdfFileName.cs, src/Libs/PdfViewer/PdfPageSplitter.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- PdfTokenReader owns PDF value parsing and formatting. PdfCrossReference owns classic xref read and incremental append. PdfPageTree is called only by PdfOutlineWriter.
- PdfFileName.Sanitize is the only filename sanitizer. PdfPageSplitter still creates the output folder before Open and still owns unique names, the 255-character cut, and the Page fallback.
- PdfPageRenderer still owns the open PdfMemDocument, the bookmark snapshot from Load, rendering, and NoDocument.
