Success: Persist markups on save
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupTests.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupStore.cs, src/Libs/PdfViewer/PdfCrossReference.cs, src/Libs/PdfViewer/PdfMarkupFile.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/StampMarkup.cs
Deviation: none
Notes for next session:
- Save writes bookmarks with PdfOutlineWriter, then PdfMarkupFile stores the MarkupStore on catalog key CSIMarkups. An empty store leaves those outline bytes unchanged when the key is absent.
- Load clears the store and ReadStore replaces it from the file. Markups added after that stay in the same store and are written on the next Save.
- Extract and split still use the source document. A file this reader cannot open as a classic cross-reference is treated as an empty markup store.
