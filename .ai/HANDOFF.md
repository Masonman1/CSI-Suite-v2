Success: Callout interaction, padding, auto-fit, and colors
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupCalloutTests.cs, src/Libs/PdfViewer.Tests/MarkupTextStyleTests.cs, src/Libs/PdfViewer/CalloutLayout.cs, src/Libs/PdfViewer/CalloutMarkup.cs, src/Libs/PdfViewer/MarkupDefaults.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/MarkupPropertyBar.xaml, src/Libs/PdfViewer/MarkupPropertyBar.xaml.cs, src/Libs/PdfViewer/MarkupPropertySurface.cs, src/Libs/PdfViewer/OverlayResources.cs, src/Libs/PdfViewer/OverlayResources.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/PointerGate.cs, src/Libs/PdfViewer/TextMarkupEditor.cs
Deviation: none
Notes for next session:
- First click sets the arrow tip. The ghost box follows the cursor until the second click places it and opens text entry. Escape during that phase stores nothing.
- Right-click a selected callout for Add leader and Fit box to text. Add leader rubber-bands until the next click. Each tip has a move handle. Delete leader is disabled when only one leader remains. Moving the box keeps every tip fixed.
- Text is inset by Overlay.CalloutPad (6). Callout defaults are border color, text color, fill color, and fill opacity. Default fill is transparent. Thickness stays on the geometry default. No border opacity. A selection edits only that callout.
