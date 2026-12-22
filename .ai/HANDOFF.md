Success: Extract the locked property-bar visual rules into one shared style set used by every property bar.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/Common.UI.Tests/ThemeManagerTests.cs, src/Libs/Common.UI/ThemeManager.cs, src/Libs/Common.UI/Themes/PropertyBar.xaml, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml, src/Libs/PdfViewer/Surface/HighlightPropertyBar.xaml, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml, src/Libs/PdfViewer/Surface/ShapePropertyBar.xaml, src/Libs/PdfViewer/Surface/StrikePropertyBar.xaml, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml
Deviation: none
Notes for next session:
- ThemeManager.Apply merges Theme.xaml then PropertyBar.xaml. PropertyBar.xaml is the only owner of the keyed property-bar styles.
- PropertyBar.IconButton has left margin 0 for the first control after a separator. PropertyBar.IconButtonSpaced uses App.ItemMargin.
- Approved labels remain Border, Fill, Scallop, and Arrow Size.
