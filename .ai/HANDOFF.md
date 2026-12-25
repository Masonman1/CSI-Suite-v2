Success: Text and zoom modes use the same tool path, and tool and property-bar handlers are no longer async void
Files: src/Libs/PdfViewer/Surface/SurfaceToolKind.cs, src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs, src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/TypewriterPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/ShapePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/RectCloudPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/HighlightPropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/StrikePropertyBar.xaml.cs, src/Libs/PdfViewer/Surface/PropertyBarColor.cs, src/Libs/PdfViewer/MarkupColorPalette.cs, src/Libs/PdfViewer.Tests/ToolSwitchTests.cs, src/Apps/Playground.App.Tests/CursorHostTests.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- SelectText and Zoom are SurfaceToolKind values; OnSelectText and OnZoomTool call ToolSwitch like the other tools.
- Tool, stamp, and property-bar handlers start Task work and observe it with DiscardedTaskFault so faults stay visible.
- Host _textMode and _zoomMode flags are gone; ApplyInteraction reads ToolSwitch.Kind.
