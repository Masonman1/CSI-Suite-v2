Success: Reduce page-1 bitmap overhead
Files: src/Libs/PdfViewer.Tests/DocumentSessionBitmapCacheTests.cs, src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: FPDF_LoadPage for page 1 moved to load in bitmap mode (~719 ms, timed as its own load step), not eliminated; session bitmap/clip renders now run on the session StaScheduler thread; page 1 show-to-Apply 1833 ms (was 3430); CropGestureTests.Standalone_host_opens_the_rewritten_crop_in_a_new_tab intermittent (ui.json in use), passes isolated.
Notes for next session:
- DocumentSession owns one PdfMemDocument; page 1 is preloaded only when VectorMode is false (IsLetter decides at load).
- DocumentSession.Release closes that page's cached FPDF page on StaScheduler under PageBitmap.Gate.
- Byte-array PageBitmap.Render still opens and disposes its own document for tests and the thumbnail child.
