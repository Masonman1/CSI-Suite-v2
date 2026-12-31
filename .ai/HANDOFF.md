Success: Diagnostic packet — isolate page-1 bitmap overhead
Files: src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: DEBUG-only timing; PdfMemDocument now also reads the existing static PageBitmap.StepSink; page 1 total 3430 ms with Task.Run queue 786 ms, FPDF_LoadPage 706 ms, FPDF_RenderPageBitmap 1685 ms, FPDF_ClosePage 130 ms, untimed 5 ms; CropGestureTests.Standalone_host_opens_the_rewritten_crop_in_a_new_tab intermittently fails in full runs (ui.json in use) and passes isolated.
Notes for next session:
- Page-1 show-to-Apply is now split into named DEBUG steps on DocumentSession.StepSink and PageBitmap.StepSink; Release behavior is unchanged.
- The remaining large costs on that path are Task.Run queue, FPDF_LoadPage, FPDF_RenderPageBitmap, and FPDF_ClosePage.
- Thumbnail child starts during Load, is alive at Show, and has exited by Apply; the diagnostic poller runs on a dedicated background thread.
