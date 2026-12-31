Last completed: Remove thumbnail hold and render-busy pause.
Next allowed: none; packet 4 of 4 is complete; stay on main.
Files: src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, src/Libs/PdfViewer/Surface/BitmapDpi.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/ThumbnailQueue.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: removed test Load_holds_thumbnails_until_first_paint_and_resumes_after_supersede (it covered only the removed hold); page 1 timing total show-to-Apply 3412.94 ms with a 938.5 ms untimed gap outside the timed steps.
