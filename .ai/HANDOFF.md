Success: PdfViewer: ND1004 - StampLoadStart snapshot for stamp load apply.
Files: src/Libs/PdfViewer/Surface/StampLoadSequence.cs, src/Libs/PdfViewer/Surface/StampLoadStart.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: Only the stamp-load parameter group was fixed; the SurfaceText/SurfaceStroke constructors and the injected-control constructors/Attach methods were left for a later decision; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
Notes for next session:
- StampLoadSequence.Apply now takes StampLoadStart plus the current closed/kind/session/switching values.
- StampLoadStart is the started snapshot: Load, Kind, Session, Switching.
- SurfaceText/SurfaceStroke constructors, ChromeState/ToolStripHighlight/SurfacePropertyBar constructors, and CalloutPropertyBar/TextBoxPropertyBar Attach were left unchanged.
