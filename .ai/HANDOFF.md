Success: Verify every property bar matches the locked visual rules under all tool switches, and confirm each bar can be dropped into another host without pulling extra concerns from SurfaceHostWindow or DocumentPane, with identical visible property-bar behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/PropertyBarVisualTests.cs, src/Libs/PdfViewer.Tests/PropertyBarHostTests.cs
Deviation: none
Notes for next session:
- The seven property bars already match 22 px height, sharp 22×22 icons, separator-owned spacing, left margin 0 after a separator, and the approved inline labels.
- Each bar UserControl loads in a plain Window after ThemeManager.Apply and does not reference SurfaceHostWindow or DocumentPane.
- SurfaceHostWindow.ShowPropertyBar remains the only visibility apply point.
