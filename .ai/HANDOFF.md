Success: Stamp catches sit in the real On* handlers, and open-failure finishes the session only after the full post-registration block.
Files: src/Libs/PdfViewer/Surface/DocumentOpenSave.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- OnChooseStamp and OnImportStamp own the stamp catch clauses; OnStamp still observes those tasks with DiscardedTaskFault.
- OnChooseStampAsync and OnImportStampAsync are gone; ImportStampFileAsync remains the import worker and has no catches.
- DocumentOpenSave sets opened = null only after AddTab, OpenDocumentAsync, and EnableNavigation succeed.
