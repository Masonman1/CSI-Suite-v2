Success: Tab strip moves out of DocumentPane
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/ContinuousViewTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/DocumentTabStrip.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DocumentTabStrip owns the tab items, the add, the drop, the find, and the height.
- DocumentPane calls DocumentTabStrip and no longer keeps its own tab collection, AddTab, DropTab, FindTab, or height logic.
- Adding a document still shows a tab; closing a tab still removes it and releases the hold; switching tabs still selects that document; the height still comes from App.NavControlHeight and App.BarPadding.
