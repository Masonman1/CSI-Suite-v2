Last completed: Replace render race with document mode.
Next allowed: stay on main for the next packet; do not merge.
Files: src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/BitmapDpi.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Letter tolerance is 1 DIP and landscape letter uses bitmap mode; continuous code is unchanged, but SupplyContinuousTextAsync now follows the document mode, so non-letter documents no longer redraw text over highlights there; there is no bitmap fallback if a vector render fails; tests were scoped, Playground.App.Tests was built but not run, and the ContinuousViewTests ShowOneFullPage failure is pre-existing.
