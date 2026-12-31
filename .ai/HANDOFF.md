Success: Add bitmap step timing diagnostic
Files: src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: DEBUG-only timing sinks: instance DocumentSession.StepSink and static PageBitmap.StepSink (static because PageBitmap is a static class; off by default, cleared by the test, default-DPI renders only); no behavior change; page 1 bitmap breakdown: Gate wait about 2.4-2.8 s (waits behind ThumbnailQueue renders on the same Gate), FPDF_LoadPage about 0.73-0.76 s, FPDF_RenderPageBitmap about 1.9-2.5 s, everything else under 50 ms each; the timing tests are diagnostics and log only; run them alone because the static sink would collect from other default-DPI renders in the same process.
Notes for next session:
- Page 1 Show skips EnsureSizeAsync because LoadAsync already stored page 1 size; the diagnostic logs the TryPageSize lookup instead.
- PageBitmap.StepSink is static and records default-DPI renders only; run Diagnostic_page_1_bitmap_step_timings alone so other default-DPI renders in the same process cannot write the sink.
- Gate wait on page 1 is about 2.4-2.8 s because ThumbnailQueue renders share PageBitmap.Gate.
