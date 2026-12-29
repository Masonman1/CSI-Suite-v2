Last completed: Show page fill before render race.
Next allowed: stay on main for the next packet; do not merge.
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Zoom was already transform-only, so it was not changed; the real show defect was an unsized unrendered surface drawing nothing until Apply (introduced in 5de6668) and was fixed with a known-size placeholder fill; per the packet, no tests were added; the pre-existing ContinuousViewTests ShowOneFullPage failure is unrelated.
