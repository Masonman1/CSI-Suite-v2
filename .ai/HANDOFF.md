Success: TypewriterPropertyBar and TextBoxPropertyBar controls use App.ItemMargin for left spacing; wrapping StackPanels stay without that margin; separator margins stay symmetric.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml
Deviation: Alignment buttons use App.ItemMargin, so App.AlignButtonMargin is no longer applied on the property bars.
Notes for next session:
- Color buttons, ComboBoxes, TextBoxes, Bold/Italic/Underline buttons, and alignment buttons on both property bars set Margin to App.ItemMargin.
- Wrapping StackPanels in TypewriterPropertyBar.xaml and TextBoxPropertyBar.xaml still have no Margin.
- Typewriter separators still use App.PropertySeparatorMargin 6,4,6,4.
