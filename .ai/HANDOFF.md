Success: DocumentOpenSave constructor shrinks
Files: src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentOpenSave takes the window, sessions, tools, layout, chrome, and fault; it no longer takes host callbacks.
- The host click handlers tell DocumentOpenSave that the user asked to open or save.
- Opening still adds the document to the tab strip and selects it; save writes the focused session and clears the fault.
