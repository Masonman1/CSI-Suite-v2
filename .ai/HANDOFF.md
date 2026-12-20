Success: Collapse the duplicated segment geometry so Line and Arrow share one owner.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/ArrowMarkup.cs, src/Libs/PdfViewer/Surface/ArrowTool.cs, src/Libs/PdfViewer/Surface/LineMarkup.cs, src/Libs/PdfViewer/Surface/LineTool.cs, src/Libs/PdfViewer/Surface/SegmentMarkup.cs, src/Libs/PdfViewer/Surface/SegmentTool.cs
Deviation: none
Notes for next session:
- SegmentMarkup owns start/end, bounds, hit-test, hits-handle, translate, and adorner setup. LineMarkup and ArrowMarkup only draw a plain line or an arrowhead.
- SegmentTool owns the shared Line and Arrow length check. SurfaceArrow still owns arrowhead drawing for ArrowMarkup and CalloutMarkup leaders.
- ExitToIdle is still the Line, Arrow, and Rectangle exit path. A handle hit selects the stroke and does not translate it.
