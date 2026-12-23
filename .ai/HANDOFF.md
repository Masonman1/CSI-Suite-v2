Success: Clean the three medium findings: surface thumbnail render faults, report pages-panel errors without a host cast, and move thumbnail-list ownership out of the host.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/PagesPanelTests.cs, src/Libs/PdfViewer.Tests/ThumbnailListTests.cs, src/Libs/PdfViewer.Tests/ThumbnailQueueTests.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/ThumbnailList.cs, src/Libs/PdfViewer/Surface/ThumbnailQueue.cs
Deviation: none
Notes for next session:
- ThumbnailQueue.Run swallows only cancellation and dispatcher shutdown. Other InvalidOperationException faults surface. Cancel disposes the CancellationTokenSource after capturing the token for the worker.
- PagesPanel reports faults through the callback the host supplies. It does not cast to SurfaceHostWindow.
- ThumbnailList owns the thumbnail collection and identity-to-index mapping. SurfaceHostWindow binds PageList from ThumbnailList.Ordered and no longer holds the thumbnail array.
