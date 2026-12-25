Success: History moves out of DocumentPane
Files: .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ViewHistory owns the back stack, the forward stack, the push, the back, the forward, and the clear.
- DocumentPane calls that owner; it no longer keeps its own history stacks, push, back, forward, or clear logic.
- Navigating still pushes the current position; back and forward still restore through SetPosition; closing a document or switching tabs still clears that document’s history.
