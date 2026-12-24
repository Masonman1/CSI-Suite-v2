Success: Document open and save move out of SurfaceHostWindow
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- DocumentOpenSave owns the open dialog, document load, session save, and fault reporting for those two operations.
- SurfaceHostWindow calls DocumentOpenSave and no longer keeps OnOpen, OnSave, or the file-dialog and session-load logic.
- Opening still adds the document to the tab strip and selects it; saving still writes the current session and clears the fault on success.
