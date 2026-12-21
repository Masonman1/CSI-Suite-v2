Success: SurfacePropertyBar hosts and shows TextBoxPropertyBar when Text Box is active.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI.Tests/ThemeManagerTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/Assets/Property/icon-align-center.png, src/Libs/PdfViewer/Assets/Property/icon-align-left.png, src/Libs/PdfViewer/Assets/Property/icon-align-right.png, src/Libs/PdfViewer/Assets/Property/icon-bold.png, src/Libs/PdfViewer/Assets/Property/icon-italic.png, src/Libs/PdfViewer/Assets/Property/icon-underline.png, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/SurfacePropertyView.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs
Deviation: none
Notes for next session:
- Text Box uses TextBoxPropertyBar; Typewriter still uses FontSizeBox plus TypewriterStyleProperties; Callout still uses the labeled style controls.
- TextBoxPropertyBar shows font family and a border-color swatch; font family is not committed, and Text Box border drawing still uses the text color.
- Property-bar widths live in Theme.xaml as App.FontFamilyWidth, App.NumericWidth, App.IconButtonSize, and App.AlignWidth.
