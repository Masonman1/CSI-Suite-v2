Success: Make the thumbnail child process lifetime correct for the rest of the app
Files: src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: No production change: close (DocumentPaneLayout.Finish), window exit (SurfaceHostWindow.CloseWindowAsync) and per-session ThumbnailQueue already dispose and kill children; tests only. One child per request per document kept. The new tests count PdfViewer.ThumbnailRenderer processes machine-wide, so they can be affected by other test classes that start children in parallel. Playground.App.Tests built only; the ContinuousViewTests ShowOneFullPage failure is pre-existing.
Notes for next session:
- Tab close goes through DocumentPaneLayout.Finish; window exit goes through SurfaceHostWindow.CloseWindowAsync FinishRemaining and DocumentSessions.Dispose; both dispose DocumentSession and ThumbnailQueue, which cancels and kills the child.
- Each DocumentSession keeps its own ThumbnailQueue and ThumbnailRendererClient; one child per request per document.
- Packet 4 of 4 is the next allowed work on main.
