Success: Clean the tab close button to a proper centered X with symmetrical 7 px clearance and a low-contrast theme-responsive background.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/Common.UI.Tests/ThemeManagerTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/Surface/DocumentTab.cs
Deviation: none
Notes for next session:
- Each tab close control is a 10×10 Path X centered in the 16×16 button, with App.CloseButtonBackground #E8E8E8 tracking theme resource changes.
- App.CloseButtonMargin is 0 and App.BarPadding is 8,4,7,4 so the button sits 7 px from the tab top, right, and bottom.
- Dirty indicator, tab height, and click-to-close are unchanged.
