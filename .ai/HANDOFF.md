Success: Make the "close the last tab in one pane of a split" sequence local to DocumentPaneLayout.
Files: src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- DocumentPaneLayout holds the empty split pane SessionChanged, copies the other pane's tabs, then CloseSplit before any listener sees the final state.
- After CloseSplit, DocumentPaneLayout raises SessionChanged from the surviving focused pane, then TabClosed.
- Tab copy onto the primary pane still happens before CloseSplit resets the second pane.
