Success: Show a fill percent mark, commit numeric property edits on Enter, and keep fill and border color on their own paint.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs, src/Libs/PdfViewer/Surface/SurfacePropertyView.cs, src/Libs/PdfViewer/Surface/SurfaceText.cs, src/Libs/PdfViewer/Surface/SurfaceTextDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/TextBoxMarkup.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml, src/Libs/PdfViewer/Surface/TextStyleMarkup.cs, src/Libs/PdfViewer/Surface/TypewriterMarkup.cs
Deviation: none
Notes for next session:
- Fill opacity boxes store the number only; a right-aligned grey % overlay does not take hits.
- Choosing a fill color while opacity is 0 commits opacity 100 so the fill paints. Enter moves focus and uses the existing LostFocus commit.
- Text box border color is Surface.TextBox.BorderColor and is drawn apart from text color. Callout border remains Surface.Callout.BorderColor.
