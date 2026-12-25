Success: Stamp load and import catches sit at a recognized boundary so ArchScanner --tree passes
Files: src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- OnChooseStamp and OnImportStamp still start the async work and observe it with DiscardedTaskFault.
- Stamp load and import catches live in OnChooseStampAsync and OnImportStampAsync, which ArchScanner treats as On* host boundaries.
- ChooseStampAsync and ImportStampAsync are gone; ImportStampFileAsync is unchanged.
