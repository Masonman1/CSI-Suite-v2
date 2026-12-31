Last completed: Reduce page-1 bitmap overhead.
Next allowed: stay on main for the next packet.
Files: src/Libs/PdfViewer.Tests/DocumentSessionBitmapCacheTests.cs, src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: FPDF_LoadPage for page 1 moved to load in bitmap mode (~719 ms, timed as its own load step), not eliminated; session bitmap/clip renders now run on the session StaScheduler thread; page 1 show-to-Apply 1833 ms (was 3430); CropGestureTests.Standalone_host_opens_the_rewritten_crop_in_a_new_tab intermittent (ui.json in use), passes isolated.
