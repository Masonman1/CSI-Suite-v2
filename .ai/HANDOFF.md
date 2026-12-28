Success: Skip re-attaching the tool and rebuilding the property bar after a property-bar value change when that work is not required.
Files: src/Apps/Playground.App.Tests/PropertyChangeHostTests.cs, src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/HighlightPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/PropertyBarColor.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/ShapePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/StrikePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/ToolSwitch.cs, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CompletePropertyChange raises Applied and does not re-attach; drawing tools already hold the live SurfaceToolDefaults instance.
- SurfacePropertyBar.Show returns without rewriting when the visible bar already displays the applied values.
- Selected-markup property changes still update the markup through SurfacePropertyCommit.
