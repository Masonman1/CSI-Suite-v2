Success: Keep keyboard ownership inside the viewer when markups are selected.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupEditTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupSelection.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- A markup selection change focuses PdfViewerControl from TakeKeyboard after the property surface is published. ViewerKeys remains the only Delete and Escape route.
- Click and marquee selection take keyboard focus even when the same markup stays selected. Property edits replace the instance and do not take focus.
- RunShown accepts optional host content and size. RaiseKey accepts an optional focused element. Do not copy those helpers.
