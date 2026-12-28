Success: Make highlight text readable both while dragging and after commit. Leave strike-through on top of the text.
Files: src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/ToolAttacher.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Highlight preview draws into PageSurface.BandPreview, which SurfacePageView places under the page text.
- Strike-through preview uses Overlay above the text; finished strike-through stays on Marks above the text.
- Other tool previews still use Overlay above the text.
