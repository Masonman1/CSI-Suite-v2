Success: Measure page sizes off the STA render thread.
Files: src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageBitmap.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The early white fill from 69b5cf3 was kept, while before 69b5cf3 an unvisited page had no fill until rendered; measured sizes are now PDFium DIPs for both single-page and continuous sizing, and a size read can still wait on PageBitmap.Gate during a bitmap render; no regression test was added because the STA thread can't be held deterministically; tests were scoped to DocumentViewTests, SurfaceTests and ContinuousViewTests, and the ContinuousViewTests ShowOneFullPage failure is pre-existing.
Notes for next session:
- DocumentSession._sizes remains the only size cache; MeasureSizesAsync opens the PDF once per batch and reads FPDF_GetPageSizeByIndexF off the STA thread.
- Present still paints the 69b5cf3 white fill as soon as the size is known, then starts the existing 1-second bitmap race.
- Size reads share PageBitmap.Gate with bitmap renders, so a discarded vector render no longer blocks first paint.
