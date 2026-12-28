Success: Add a rectangle mode to the cloud tool.
Files: src/Libs/Common.UI/Themes/PropertyBar.xaml, src/Libs/PdfViewer.Tests/CloudRectangleTests.cs, src/Libs/PdfViewer/Surface/CloudTool.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfaceDefaults.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs, src/Libs/PdfViewer/Surface/SurfacePropertyView.cs, src/Libs/PdfViewer/Surface/SurfaceStroke.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CloudTool owns both freeform and rectangle gestures; the toggle off keeps click-to-vertex freeform unchanged.
- A committed rectangle cloud is a normal four-vertex CloudMarkup; handles, scallop, and invert stay on that markup.
- The cloud Rectangle toggle persists as the Cloud Rectangle default in ui.json via UIPersistence (off when absent), so toggle on, restart, and confirm it is still on.
