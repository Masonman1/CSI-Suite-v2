Success: TypewriterPropertyBar color swatch is a square Button that matches the ComboBox height, opens the color picker with Transparent, and shows a diagonal red line when the color is transparent.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/MarkupColorDialogTests.cs, src/Libs/PdfViewer/MarkupColorChoice.cs, src/Libs/PdfViewer/MarkupColorDialog.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml
Deviation: TypewriterPropertyBar keeps the current named-control layout and sources its 22, 18, and separator sizes from Theme.xaml so the architecture scan can pass.
Notes for next session:
- Typewriter color is the named Button ColorSwatch; SurfacePropertyBar looks it up by name and applies solid or transparent appearance in ShowTypewriterColor.
- Typewriter color click uses MarkupColorDialog.TryPick, which offers Transparent and then the existing ColorDialog.
- TextBoxPropertyBar still uses labeled Border swatches and the original ColorDialog path.
