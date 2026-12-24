Success: Convert narrow-page center in page coordinates on mixed-width documents
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/ViewportPagesTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/ViewportPages.cs
Deviation: none
Notes for next session:
- DocumentPane.SetPosition remains the only position writer; leaving continuous still converts through SinglePagePosition.
- ViewportPages.VisibleCenterX returns the current page coordinate by subtracting PageLeft from the content center.
- Uniform-width pages keep PageLeft 0; mixed-width narrow pages stay centered after continuous is toggled off.
