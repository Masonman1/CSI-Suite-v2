Success: Fix callout Fit box to text clipping
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupCalloutTests.cs, src/Libs/PdfViewer/CalloutLayout.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- Fit measures the text and expands by Overlay.CalloutPad (6) on every side. StoredSpan keeps the stored inner size at least that text. Do not clamp the box to the page.
- Right-click a selected callout for Add leader and Fit box to text. Leaders stay fixed when the box is fitted or moved. Delete leader is disabled when only one leader remains.
- Text is inset by Overlay.CalloutPad (6). Callout defaults are border color, text color, fill color, and fill opacity. Default fill is transparent. Thickness stays on the geometry default. No border opacity. A selection edits only that callout.
