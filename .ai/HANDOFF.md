Success: Fix zoom-to-extents (ShowFitted)
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- DocumentPane remains the only owner of position; One Full Page only calls ShowFitted.
- ShowFitted always computes a fresh fit from the current viewport and page size, then calls SetPosition once.
- ApplyView still restores a saved PageViewState when one exists; ShowFitted does not.
