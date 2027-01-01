Success: PdfViewer: ND1901 - per-window palette, readonly PDFium init, remove StepSink timing hook.
Files: src/Libs/PdfViewer.Tests/DocumentSessionBitmapCacheTests.cs, src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/PdfMemDocument.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: StepSink/ReportStep timing hooks were removed and PageLoadTimingTests was deleted at Jim's request; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
Notes for next session:
- PageBitmap.StepSink, DocumentSession.StepSink, ReportStep, and the DEBUG timing seams are gone; production src has no remaining non-readonly static fields.
- MarkupColorPalette still stores the open Popup on the owning Window through a readonly attached DependencyProperty; PdfLibrary still initializes PDFium through a readonly Lazy.
- DocumentSessionBitmapCacheTests.Trim_releases_the_cached_pdfium_page_and_the_page_re_renders still asserts clip pixels after eviction.
