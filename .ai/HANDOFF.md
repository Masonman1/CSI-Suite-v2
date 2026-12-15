Success: Add the correct pointers and behaviors for the remaining toolbar tools. Select Text highlights text and supports Ctrl+C. The page-number textbox navigates the active pane and displays in the form `4 (4 of 125)`.
Files: src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: PdfViewerControlTests was not in the file list; tests were added for the tool pointers, Select Text, and the page textbox.
Notes for next session:
- Scrolling Pages shows the hand cursor while that pane is continuous. Select Text uses the I-beam. The zoom cursor is an in-memory magnifier, and Ctrl zooms out.
- Select Text reads PDFium character boxes from a short-lived copy of the open document. The renderer is unchanged.
- PageNumber is the active pane's `n (n of total)` string. CurrentPage and Zoom stay on the primary pane.
