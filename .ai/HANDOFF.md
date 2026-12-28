Success: Make mode buttons that represent lasting states show an active color, independently of each other.
Files: src/Apps/Playground.App.Tests/ModeButtonHostTests.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs, src/Libs/PdfViewer/Surface/ModeButtonHighlight.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- ModeButtonHighlight paints continuous, fitted single-page, and split-orientation buttons with App.ActiveTool or App.ToolBackground.
- DocumentPane.IsFitted compares the current single-page position to SinglePagePresentation.ShowFitted.
- ToolStripHighlight still owns tool-button highlighting; transient chrome buttons stay plain.
