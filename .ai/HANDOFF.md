Success: Set the height of all controls in TypewriterPropertyBar and TextBoxPropertyBar to 22 px.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml
Deviation: none
Notes for next session:
- Icon buttons keep App.IconButtonSize for width and use App.PropertyControlHeight for height.
- Color buttons still bind square size to FontBox ActualHeight, which is now App.PropertyControlHeight.
- App.IconButtonSize remains 24.
