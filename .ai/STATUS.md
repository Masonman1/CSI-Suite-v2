Last completed: Break down page-1 bitmap timing into named DEBUG steps.
Next allowed: stay on main for the next packet.
Files: src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: DEBUG-only timing; PdfMemDocument now also reads the existing static PageBitmap.StepSink; page 1 total 3430 ms with Task.Run queue 786 ms, FPDF_LoadPage 706 ms, FPDF_RenderPageBitmap 1685 ms, FPDF_ClosePage 130 ms, untimed 5 ms; CropGestureTests.Standalone_host_opens_the_rewritten_crop_in_a_new_tab intermittently fails in full runs (ui.json in use) and passes isolated.
