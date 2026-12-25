Success: Callers stop reaching into Primary, Second, and Focus
Files: src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentPaneLayout is the only type that reads Primary, Second, and Focus.
- SurfaceHostWindow calls DocumentPaneLayout methods for pane operations; it no longer reads those properties.
- Opening a document, closing a document, switching focus, and updating chrome still behave the same; restore still applies position through SetPosition.
