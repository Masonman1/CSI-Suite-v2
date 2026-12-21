Success: In TypewriterPropertyBar.xaml and TextBoxPropertyBar.xaml, remove the left margin from any control that sits immediately to the right of a separator Border.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml
Deviation: none
Notes for next session:
- Typewriter BoldButton and AlignLeftButton sit immediately to the right of separator Borders and no longer set App.ItemMargin.
- Other Typewriter and TextBox property-bar controls still set Margin to App.ItemMargin.
- TextBoxPropertyBar has no separator Borders, so no control margins changed there.
