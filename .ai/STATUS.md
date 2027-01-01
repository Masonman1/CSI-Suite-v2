Last completed: PdfViewer: ND1901 - per-window palette, readonly PDFium init, remove StepSink timing hook.
Next allowed: stay on main for the next packet.
Files: src/Libs/PdfViewer.Tests/DocumentSessionBitmapCacheTests.cs, src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: StepSink/ReportStep timing hooks were removed and PageLoadTimingTests was deleted at Jim's request; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
