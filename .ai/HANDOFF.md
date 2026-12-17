Success: Callout tool — arrow, elastic placement, multi-leader, and delete
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupCalloutTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer/CalloutLayout.cs, src/Libs/PdfViewer/CalloutMarkup.cs, src/Libs/PdfViewer/CalloutSession.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/MarkupSelection.cs, src/Libs/PdfViewer/OverlayResources.cs, src/Libs/PdfViewer/OverlayResources.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer/PointerGate.cs, src/Libs/PdfViewer/TextMarkupEditor.cs
Deviation: none
Notes for next session:
- First click sets the arrow tip. The ghost box follows the cursor until the second click places it and opens text entry. Escape during that phase stores nothing.
- Arrow tips stay fixed. Moving the box rubber-bands every leader. Right-click adds a leader on the selected callout. The × deletes that leader, and the last leader deletes the callout.
- Text entry follows typewriter: Enter or focus-loss commits, Escape cancels a new callout, Shift+Enter inserts a newline. The box and handles are hidden during edit.
