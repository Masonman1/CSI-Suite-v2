Success: Packet 1 — Document mode replaces the race
Files: src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/BitmapDpi.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Letter tolerance is 1 DIP and landscape letter uses bitmap mode; continuous code is unchanged, but SupplyContinuousTextAsync now follows the document mode, so non-letter documents no longer redraw text over highlights there; there is no bitmap fallback if a vector render fails; tests were scoped, Playground.App.Tests was built but not run, and the ContinuousViewTests ShowOneFullPage failure is pre-existing.
Notes for next session:
- DocumentSession._vectorMode is set once per load from page 1 size; RenderAsync is the only vector/bitmap choice and PageSurface still owns Apply.
- Letter is portrait 816 × 1056 DIPs within 1 DIP; landscape letter and every other size use the 150 DPI bitmap.
- Continuous clip rendering is unchanged; SupplyContinuousTextAsync still calls EnsureRenderedAsync, so highlight text now follows the document mode.
