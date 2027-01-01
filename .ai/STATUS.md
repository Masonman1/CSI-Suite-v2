Last completed: PdfViewer: restore thumbnail drag ghost and insert line (offset-free snapshot; bar follows current list).
Next allowed: stay on main for the next packet.
Files: src/Libs/PdfViewer.Tests/ThumbnailDragVisualTests.cs, src/Libs/PdfViewer/Surface/PagesPanel.cs, src/Libs/PdfViewer/Surface/ThumbnailInsertBar.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The ghost bug dates to cfc575d, which drew only for thumbnails at offset 0, and the insert-bar bug dates to 91ffce9, which left the bar on the previous list; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
