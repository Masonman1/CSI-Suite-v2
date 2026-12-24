Success: SetPosition writes the stored position once
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer.Tests/DocumentViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs
Deviation: none
Notes for next session:
- DocumentPane.SetPosition stores the given Position once and applies it.
- DocumentPane.Read returns the page-local horizontal Center so a later SetPosition keeps the placed value.
- After SetPosition, View.Position matches the given value even if the page surface is collapsed or the viewport size differs.
