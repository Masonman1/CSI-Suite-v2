Success: New bookmark starts in edit mode with text selected.
Files: src/Libs/PdfViewer.Tests/BookmarkEditTests.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Escape on a new bookmark keeps it titled "Bookmark" under the existing rename rule.
Notes for next session:
- OnBookmarkNew commits through CommitBookmarks, realizes the tree with UpdateLayout, then calls BeginRename on the reselected item.
- BeginRename is the single editor for Rename and New; it already selected all text before this packet.
- Escape restores the header to Bookmark and leaves the new bookmark in the tree.
