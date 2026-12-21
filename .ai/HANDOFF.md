Success: Add Arrow Size, rectangle and cloud group labels, and a cloud scallop invert button on the property-bar surface.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/ArrowMarkup.cs, src/Libs/PdfViewer/Surface/CalloutMarkup.cs, src/Libs/PdfViewer/Surface/CloudMarkup.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml, src/Libs/PdfViewer/Surface/ShapePropertyBar.xaml, src/Libs/PdfViewer/Surface/StrokeMarkup.cs, src/Libs/PdfViewer/Surface/SurfaceArrow.cs, src/Libs/PdfViewer/Surface/SurfaceDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs, src/Libs/PdfViewer/Surface/SurfacePropertyView.cs, src/Libs/PdfViewer/Surface/SurfaceStroke.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs
Deviation: none
Notes for next session:
- Arrow Size persists as Surface.Arrow.ArrowSize and is shown only for Arrow on ShapePropertyBar.
- Rectangle and Cloud Border/Fill labels match TextBoxPropertyBar; Cloud also labels Scallop and hosts InvertButton.
- Invert persists as Surface.Cloud.Invert and toggles scallop sweep; default remains the previous direction.
