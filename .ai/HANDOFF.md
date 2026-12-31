Success: Packet 2 of 4 — wire ThumbnailQueue to the child process
Files: src/Apps/PdfViewer.ThumbnailRenderer/Program.cs, src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, src/Libs/PdfViewer.Tests/ThumbnailRendererClientTests.cs, src/Libs/PdfViewer/Surface/ThumbnailQueue.cs, src/Libs/PdfViewer/Surface/ThumbnailRendererClient.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Protocol changed to PDF bytes on stdin with the page number as the only argument because crop/extract tabs and inserted-page sessions have no matching file; one child process per page, 8-page thumbnails 274 ms before and 1217 ms after, page 1 Gate wait stays about 0 ms (show-to-Apply 2697 ms); a failed page reports through Report and stays blank while the queue continues; thumbnail hold unchanged; Playground.App.Tests built only; the ContinuousViewTests ShowOneFullPage failure is pre-existing.
Notes for next session:
- ThumbnailQueue calls ThumbnailRendererClient with session PDF bytes; the child reads those bytes from stdin and takes only the page number as an argument.
- Cancel, Dispose, reload, and session dispose cancel the queue token so the client kills the child; a failed page reports through Report and stays blank while later pages continue.
- HoldThumbnails and PageRenderBusy are unchanged; packet 3 of 4 is the next allowed work on main.
