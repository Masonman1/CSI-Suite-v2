Success: PdfViewer: ND1901 - per-window open palette (attached DP) and readonly Lazy PDFium init.
Files: src/Apps/Playground.App.Tests/MarkupColorPaletteWindowTests.cs, src/Libs/PdfViewer/MarkupColorPalette.cs, src/Libs/PdfViewer/PdfLibrary.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: PageBitmap.StepSink (a static used only by DEBUG tests) was left unchanged and is waiting for Jim's decision; MarkupColorPaletteWindowTests was not run because Playground.App.Tests is build-only here without SYNCFUSION_LICENSE_KEY; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
Notes for next session:
- MarkupColorPalette stores the open Popup on the owning Window through a readonly attached DependencyProperty; CloseOpen only closes that window's palette.
- PdfLibrary.EnsureInitialized still runs FPDF_InitLibrary once, now through a readonly Lazy.
- PageBitmap.StepSink remains a DEBUG static test seam pending Jim's decision.
