Last completed: Verify whether a pointer event can still reach both page panes at once. If it can, introduce a single PointerRouter that hit-tests the pane under the cursor and routes the event only to that pane. Tools continue to report the cursor they want; the existing cursor owner applies it. If isolation is already correct, make no production change. No change to view-state ownership, markup tools, selection range, or splitter behavior. Visible behavior of every other surface element must remain identical to the current rewrite/viewer-surface state.
Next allowed: stay on rewrite/viewer-surface for the next packet; do not merge.
Files: .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
