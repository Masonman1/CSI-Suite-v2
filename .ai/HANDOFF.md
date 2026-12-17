Success: Crop stamps to content and place them centered on the click.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/StampLibraryTests.cs, src/Libs/PdfViewer/OverlayResources.cs, src/Libs/PdfViewer/OverlayResources.xaml, src/Libs/PdfViewer/StampAppearance.cs, src/Libs/PdfViewer/StampContent.cs, src/Libs/PdfViewer/StampMarkupLayout.cs, src/Libs/PdfViewer/StampMarkupSession.cs
Deviation: none
Notes for next session:
- StampContent.Apply crops a rendered stamp to non-transparent pixels, then expands each side by the larger of Overlay.StampPadFraction of that side or Overlay.StampPadInches. The box is at least twice Overlay.HandleSize and stays on the stamp page. A fully opaque page, or a page with no ink, keeps the full page size. The library still stores the original PDF bytes.
- A click places that cropped box so its center is under the pointer, shifted only enough that the grips stay on the page. A drag still anchors at the press point and uses the pointer distance as the scale. Text and image stamps stay top-left at the click.
- Move, resize, selection, and grips use StampMarkupLayout bounds, which are the cropped content size. VectorPage.RenderToDrawing remains the only page display.
