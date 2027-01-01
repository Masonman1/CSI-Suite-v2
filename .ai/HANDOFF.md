Success: PdfViewer: restore thumbnail drag ghost and insert line (offset-free snapshot; bar follows current list).
Files: src/Libs/PdfViewer.Tests/ThumbnailDragVisualTests.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/ThumbnailInsertBar.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The ghost bug dates to cfc575d, which drew only for thumbnails at offset 0, and the insert-bar bug dates to 91ffce9, which left the bar on the previous list; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
Notes for next session:
- PagesPanel.Snapshot paints the thumbnail through a VisualBrush onto a DrawingVisual at (0,0) so a ListBoxItem offset is not clipped out of the ghost bitmap.
- DropBar is the single insert-bar removal point; ShowInsertion drops the bar when List is no longer the adorned element.
- ThumbnailDragVisualTests asserts a non-null ghost Source with non-zero pixel size and opaque pixels.
