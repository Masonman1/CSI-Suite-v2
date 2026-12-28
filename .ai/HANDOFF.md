Success: When a markup tool is active, a click on an existing page markup must not select it.
Files: src/Libs/PdfViewer.Tests/MarkupToolClickTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- PageSurface.PointerDown selects an existing markup only when idle or SurfacePointerTool is attached.
- A non-select markup tool click on an existing markup clears selection and starts that tool's gesture.
- Empty-page clicks with a draw tool still start the same gesture path.
