Success: Make the live highlight and strike-through preview draw under the text, matching the finished highlight layer.
Files: src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfacePageView.cs, src/Libs/PdfViewer/Surface/ToolAttacher.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Highlight and strike-through preview draws into PageSurface.BandPreview.
- SurfacePageView places the band preview visual between finished highlights and text.
- Other tool previews still use Overlay above the text.
