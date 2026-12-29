Success: Restore the non-blocking page show and zoom path.
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Zoom was already transform-only, so it was not changed; the real show defect was an unsized unrendered surface drawing nothing until Apply (introduced in 5de6668) and was fixed with a known-size placeholder fill; per the packet, no tests were added; the pre-existing ContinuousViewTests ShowOneFullPage failure is unrelated.
Notes for next session:
- DocumentSession.RaceAsync remains the only vector/bitmap chooser; PageSurface.Apply remains the upgrade point after the race.
- PageSurface.UseSize lets DrawPageContent paint the existing page fill before Apply when the session already knows the page size.
- DocumentSession.EnsureSizeAsync measures one missing page on the existing STA scheduler; Present shows first, then redraws the fill if that measure was needed.
