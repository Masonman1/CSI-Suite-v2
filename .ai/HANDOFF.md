Success: Make ExtractPagesDialog match the approved sample layout.
Files: src/Libs/Common.UI.Tests/ThemeManagerTests.cs, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer.Tests/ExtractPagesTests.cs, src/Libs/PdfViewer/Surface/ExtractPagesDialog.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: The range box is collapsed and disabled unless Page range is selected; no approved-sample asset exists in the repo, so the layout follows the listed requirements; App.SectionMargin was added to Theme.xaml.
Notes for next session:
- ApplyRangeBox is the only place that shows, hides, enables, and disables the range box; it is visible and enabled only when Page range is checked.
- ExtractPagesDialog.HideIcon is private to that dialog and runs from OnSourceInitialized; no shared icon-hiding helper existed.
- Dialog padding uses App.Padding, field width uses App.FieldWidth, section gaps use App.SectionMargin, and Cancel spacing uses App.CloseButtonMargin.
