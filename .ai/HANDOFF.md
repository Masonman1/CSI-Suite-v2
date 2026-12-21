Success: TypewriterPropertyBar and TextBoxPropertyBar wrapping StackPanels no longer use App.ItemMargin; App.PropertySeparatorMargin remains 6,4,6,4.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml
Deviation: none
Notes for next session:
- Wrapping StackPanels in TypewriterPropertyBar.xaml and TextBoxPropertyBar.xaml no longer set Margin to App.ItemMargin.
- App.PropertySeparatorMargin is already the symmetric value 6,4,6,4 in Theme.xaml.
- Align button margins App.AlignButtonMargin are unchanged.
