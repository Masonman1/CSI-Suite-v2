Success: Hold thumbnails until the first page paint
Files: src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Added instance field DocumentSession._thumbnailHold so the load-time hold on _renderingPages is released exactly once; continuous bitmap clip renders now also count in _renderingPages; a session that is loaded but never rendered keeps thumbnails paused until its first page or clip render; page 1 of test_page.pdf Gate wait 2368 ms to 0.001 ms and show-to-Apply 5436 ms to 2675 ms; Playground.App.Tests built only; the ContinuousViewTests ShowOneFullPage failure is pre-existing.
Notes for next session:
- LoadCoreAsync still calls _thumbnails.Start; HoldThumbnails keeps _renderingPages above zero until the first RenderAsync or EnsureClipAsync finally releases _thumbnailHold.
- PageRenderBusy remains the ThumbnailQueue pause predicate; WaitTurn is unchanged.
- A session loaded but never rendered keeps thumbnails paused until its first page or clip render.
