Success: Clean SurfaceHostWindow so its only remaining responsibility for the property bars is swapping the correct UserControl for the active tool, with identical visible property-bar behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs
Deviation: none
Notes for next session:
- SurfaceHostWindow.ShowPropertyBar is the only visibility apply point for the seven property-bar UserControls.
- SurfacePropertyBar receives the named bars, wires Attach, populates, and returns the bar to show.
- DocumentPane still does not touch property-bar controls.
