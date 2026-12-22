Success: Await every property-bar color commit the same way as numeric and style commits, with every color button on PropertyBarColor.Open and every fill-opacity box showing the overlaid grey percent.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/MarkupColorPalette.cs, src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/HighlightPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/PropertyBarColor.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/ShapePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/StrikePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml.cs
Deviation: none
Notes for next session:
- Color click still only opens the palette; persist starts on pick and is awaited through PropertyBarColor.Open.
- The seven bars already used PropertyBarColor.Open, and the three fill-opacity boxes already showed the overlaid grey percent; this packet did not change XAML, defaults, or ShownFillOpacity.
- PropertyBarColor, PropertyNumericEnter, PropertyTextSelect, PropertyBarAlign, and PropertyComboAlignment remain the shared owners.
