Success: TypewriterPropertyBar and TextBoxPropertyBar color buttons are square, open Syncfusion ColorPickerPalette with No Color, and commit through SurfacePropertyBar.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/Playground.App.Tests.csproj, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/MarkupColorDialogTests.cs, src/Libs/PdfViewer/MarkupColorChoice.cs, src/Libs/PdfViewer/MarkupColorDialog.cs, src/Libs/PdfViewer/MarkupColorPalette.cs, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml
Deviation: none
Notes for next session:
- Property-bar color buttons are named ColorSwatch, TextColorSwatch, BorderColorSwatch, and FillColorSwatch; SurfacePropertyBar applies solid or transparent appearance in ShowColor.
- MarkupColorPalette.Open shows ColorPickerPalette with NoColorVisibility Visible; other markup color buttons still use MarkupColorDialog.
- Text box border color still follows text color, matching TextBoxMarkup.
