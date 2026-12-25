Success: ChromeNavigationSync constructor shrinks
Files: src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- ChromeNavigationSync takes the chrome controls and layout; it no longer takes host callbacks.
- The host tells ChromeNavigationSync when the focused pane changes and when a bookmark or page number is selected.
- Changing the focused pane still updates the page field, label, and buttons; selecting a bookmark or typing a page number still shows that page.
