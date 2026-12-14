Success: Add split-by-page to PdfViewerControl.
Files: src/Libs/PdfViewer/PdfFileWriter.cs, src/Libs/PdfViewer/PdfText.cs, src/Libs/PdfViewer/PdfPageSplitter.cs, src/Libs/PdfViewer/PdfOutline.cs, src/Libs/PdfViewer/PdfPageCropper.cs, src/Libs/PdfViewer/PdfOutlineWriter.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfSplitTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- SplitByPage reads the source file from disk. A null or whitespace path uses the last successful Load path.
- Files go in a folder named with the source file name without its extension. The name is the first outline bookmark for that page, else the page label, else Page N.
- Unsaved bookmark edits stay in the viewer and do not change the written file names.
