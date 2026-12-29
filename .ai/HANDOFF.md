Success: Change the crop gesture so the rectangle is drawn and remains adjustable (move and resize handles) until the user presses Enter.
Files: src/Libs/PdfViewer.Tests/CropGestureTests.cs, src/Libs/PdfViewer/Surface/CropTool.cs, src/Libs/PdfViewer/Surface/HandleDrag.cs, src/Libs/PdfViewer/Surface/ISurfaceTool.cs, src/Libs/PdfViewer/Surface/MarkupMove.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CropTool keeps the rectangle adjustable until Enter; Esc cancels; rewrite and the new tab happen only on Finish.
- PageSurface starts adjust from ISurfaceTool.Adjustable and refreshes through Adjusted; HandleDrag and MarkupMove remain the handle and move owners.
- PdfCropRewrite is still the only rewrite owner and sets MediaBox, CropBox, and clip on the new single-page PDF.
