Success: Write the converted single-page position to the per-page map
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- LeaveContinuous writes the converted page, zoom, and center to the per-page map after SetPosition.
- SetPosition remains the only live-position writer; the map write is the stored per-page record.
- Returning to the page after a page change restores the converted center and zoom.
