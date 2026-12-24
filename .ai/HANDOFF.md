Success: Realize does not clear a recycled visual’s new clip, and scroll lookup is constant time
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/ContinuousPages.cs
Deviation: none
Notes for next session:
- ContinuousPages remains the owner of which pages are realized. Realize still binds only pages in the viewport.
- When Realize releases clips, it keeps a visual that has already been recycled onto a newly visible page.
- Realize looks up the item for a visible page in constant time; it does not scan _items.
