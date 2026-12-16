Success: Finish the stroke markup interaction model so line and rectangle markups are fully usable.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupEditTests.cs, src/Libs/PdfViewer.Tests/MarkupPropertyTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer/CropSession.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/MarkupPropertyBar.xaml, src/Libs/PdfViewer/MarkupSession.cs, src/Libs/PdfViewer/MarkupToolState.cs, src/Libs/PdfViewer/PdfMarkup.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/PointerGate.cs, src/Libs/PdfViewer/RectResize.cs
Deviation: none
Notes for next session:
- The property bar is visible when a markup tool is active or a markup is selected, and collapsed only when neither is true. Stop remains only while a tool is active.
- PdfMarkup stays immutable. Move and resize go through With and Replace. Handle hit-testing and handle positions live on MarkupSession next to Hits.
- Rectangle edge resize lives in RectResize. CropSession and markup resize both call it. Stroke minimum size is MarkupSession.MinimumSize.
