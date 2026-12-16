Success: On `refactor/tool-strategy`, replace the toolbar’s `Click=` handlers with commands. The toolbar becomes a pure view. Observable behavior is unchanged.
Files: src/Libs/PdfViewer/ViewerCommand.cs, src/Libs/PdfViewer/ViewerCommands.cs, src/Libs/PdfViewer/PaneClose.cs, src/Libs/PdfViewer/PagePane.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfViewerControlTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Toolbar and close buttons bind to ViewerCommands. The toolbar has no Click handlers.
- Page targets come from PagePane. PaneClose promotes the secondary view only when the primary pane closes while split.
- Commands call SetTool, UsePan, FitPage, GoToPage, Split, Travel, or ToggleScrolling.
