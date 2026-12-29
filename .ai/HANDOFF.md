Success: Fix the crop rewrite so the clip is actually written.
Files: src/Libs/PdfViewer.Tests/CropGestureTests.cs, src/Libs/PdfViewer.Tests/CropRewriteClipTests.cs, src/Libs/PdfViewer.Tests/RewrittenPdfPage.cs, src/Libs/PdfViewer/PdfCropRewrite.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- PdfCropRewrite generates page content, inserts the rectangular clip, then generates again so the saved stream contains the clip operator.
- MediaBox and CropBox stay the crop rectangle; intersecting objects remain whole; the rewritten PDF still opens in a new tab.
- RewrittenPdfPage owns content-stream ref resolution and page-object bounds for the crop tests.
