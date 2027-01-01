Success: Fix ND3121 suppression so it matches the type NDepend reports it on.
Files: SETUP_NDEPEND.md, src/Apps/PdfViewer.App/GlobalSuppressions.cs, src/Apps/PdfViewer.ThumbnailRenderer/GlobalSuppressions.cs, src/Apps/Playground.App/GlobalSuppressions.cs, src/Libs/PdfViewer/GlobalSuppressions.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The expected ND3121 reporting type is MarkupColorPalette or PageSurface in PdfViewer, not PdfViewer.App, and this needs confirming in Jim's next NDepend report; the known ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered failure remains.
Notes for next session:
- ND3121 now uses assembly-level Scope=deep on PdfViewer, PdfViewer.App, Playground.App, and PdfViewer.ThumbnailRenderer.
- Confirm Jim's next NDepend report flags MarkupColorPalette or PageSurface in PdfViewer, not a type in PdfViewer.App.
- CODE_ANALYSIS remains defined in Directory.Build.props so SuppressMessage attributes survive into IL.
