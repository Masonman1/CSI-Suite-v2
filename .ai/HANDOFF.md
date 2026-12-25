Success: Callers stop reaching into Strip
Files: src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentPane is the only type that reads Strip.
- DocumentPaneLayout calls DocumentPane.AddTab, HasTab, TabCount, and SessionAt; SurfaceHostWindow still uses layout AddTab and HasTab.
- Adding a document still shows a tab, closing a tab still removes it and releases the hold, and switching tabs still selects that document.
