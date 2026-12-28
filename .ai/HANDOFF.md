Success: Coalesce continuous clip renders on window resize so one resize does not start RenderVisibleClipsAsync multiple times.
Files: src/Libs/PdfViewer.Tests/ContinuousResizeClipTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- OnRootSizeChanged queues one continuous clip render per dispatcher tick even when Root, Page, and Continuous.Scroll all raise SizeChanged.
- Continuous mode still renders the visible clips after a real size change.
- Single-page resize still reapplies the stored position and raises ViewChanged.
