Success: Replace the custom DocumentTab and DocumentTabStrip with a WPF TabControl per pane.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentSession.cs, src/Libs/PdfViewer/Surface/DocumentTab.cs, src/Libs/PdfViewer/Surface/DocumentTabStrip.cs, src/Libs/PdfViewer/Surface/DocumentTabs.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- Each DocumentPane owns one TabControl; TabItems use the DocumentTabs.xaml header template for title, dirty asterisk, and close button.
- The host still owns open DocumentSessions. A session may appear in more than one pane TabControl; each pane keeps its own view state.
- Closing the last TabItem that references a session closes that session immediately. Opening a PDF adds a TabItem to every pane and binds only the focused pane.
