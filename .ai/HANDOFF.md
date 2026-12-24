Success: Continuous scroll does not walk the visual tree for every page on every scroll
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/ContinuousPages.cs
Deviation: none
Notes for next session:
- ContinuousPages remains the owner of which pages are realized. On scroll, Realize uses VisibleClips page bounds and the item container generator; it no longer walks the visual tree of every page.
- SizeRealized binds a container the first time it is generated so unrealized-size pages still contribute to the scroll extent. ApplyClip still lands only on pages in the viewport.
- VisibleClips remains the clip decision and still uses ViewportPages.Intersecting.
