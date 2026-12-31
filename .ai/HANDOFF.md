Success: Packet 4 of 4 — remove the thumbnail-hold / pause logic
Files: src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, src/Libs/PdfViewer/Surface/BitmapDpi.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/ThumbnailQueue.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: removed test Load_holds_thumbnails_until_first_paint_and_resumes_after_supersede (it covered only the removed hold); page 1 timing total show-to-Apply 3412.94 ms with a 938.5 ms untimed gap outside the timed steps.
Notes for next session:
- Thumbnails start as soon as a document loads; HoldThumbnails, PageRenderBusy, and the queue pause are gone.
- Full-page and clip renders stay on in-process PDFium; thumbnails stay on the child process.
- Packet 4 of 4 is complete on main.
