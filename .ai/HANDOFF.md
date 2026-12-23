Success: Clean the tab close button so it is a plain white X.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/DocumentTabHostTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/Surface/DocumentTab.cs
Deviation: The close X uses the dark tab-title color so it stays visible on the light tab.
Notes for next session:
- Each tab close control is a chromeless × with no border, fill, or default button template.
- Clicking the X still closes that pane tab; the session closes only when no pane tab still references it.
- The dirty mark is unchanged.
