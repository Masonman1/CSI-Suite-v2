Success: Add a small amount of padding between the markup toolbar label text and the button border (top and bottom of the label). Make the vertical spacing above and below the property-bar buttons match the vertical spacing used by the other toolbars.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/Common.UI.Tests/ThemeManagerTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/MarkupToolbarAssert.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml
Deviation: none
Notes for next session:
- Markup label Borders use App.MarkupLabelPadding 0,2,0,2.
- PropertiesBar, MarkupBar, and NavigationBar still share App.BarPadding 8,4,8,4.
- The property-bar Grid MinHeight is App.PropertyControlHeight; Text Box labels and Callout’s second row can still make that bar taller.
