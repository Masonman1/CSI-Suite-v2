Success: Verify whether a pointer event can still reach both page panes at once. If it can, introduce a single PointerRouter that hit-tests the pane under the cursor and routes the event only to that pane. Tools continue to report the cursor they want; the existing cursor owner applies it. If isolation is already correct, make no production change. No change to view-state ownership, markup tools, selection range, or splitter behavior. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Files: .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- Split page panes do not overlap; hit-testing returns only the pane under the cursor, including pane edges.
- A parked click or move reaches only that pane. Mouse capture keeps drag events on the originating pane even when the cursor crosses into the other pane.
- Isolation was already correct, so no PointerRouter was added. SurfacePageView remains the cursor owner.
