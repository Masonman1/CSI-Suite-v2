Last completed: Cover thumbnail child lifetime on close, exit, and tabs.
Next allowed: stay on main for the next packet; do not merge.
Files: src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: No production change: close (DocumentPaneLayout.Finish), window exit (SurfaceHostWindow.CloseWindowAsync) and per-session ThumbnailQueue already dispose and kill children; tests only. One child per request per document kept. The new tests count PdfViewer.ThumbnailRenderer processes machine-wide, so they can be affected by other test classes that start children in parallel. Playground.App.Tests built only; the ContinuousViewTests ShowOneFullPage failure is pre-existing.
