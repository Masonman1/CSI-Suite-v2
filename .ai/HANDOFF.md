Success: When the showing tab closes and another tab remains, keep the remaining page drawing if it is still valid so close returns without a full re-render.
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer.Tests/TabCloseDrawingTests.cs, src/Libs/PdfViewer.Tests/DocumentPaneTabs.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- DocumentPane.LeaveSession drops single-page holds without Abandon; DropHeld still abandons on page switch, continuous leave, close, and dispose. ShowsContinuous is the one continuous-visible predicate.
- DocumentPaneTabs owns LaidOutPane, CloseTab, TabStrip, and FindCloseButton for ContinuousViewTests and TabCloseDrawingTests.
- Pre-existing copies left unchanged: LaidOutPane in ContinuousResizeClipTests and DocumentViewTests; CloseTab in DocumentTabHostTests and PaneFocusChromeHostTests.
