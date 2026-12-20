Success: Persist the stamp library and open a picker when Stamp is activated.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/HostStampLibrary.cs, src/Apps/PdfViewer.App.Tests/MainWindowCloseTests.cs, src/Apps/PdfViewer.App.Tests/MainWindowSurfaceTests.cs, src/Apps/PdfViewer.App/App.xaml.cs, src/Apps/Playground.App.Tests/HostStampLibrary.cs, src/Apps/Playground.App.Tests/SurfaceHostCloseTests.cs, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Apps/Playground.App/App.xaml.cs, src/Libs/Common.Core.Tests/StampLibraryPathTests.cs, src/Libs/Common.Core.Tests/UiJsonPathTests.cs, src/Libs/Common.Core/StampLibraryPath.cs, src/Libs/Common.Core/UiJsonPath.cs, src/Libs/PdfViewer/Surface/StampPicker.cs, src/Libs/PdfViewer/Surface/StampSource.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs
Deviation: none
Notes for next session:
- StampLibraryPath.Build places stamps under LocalApplicationData\CSI Suite\{app}\stamps; the host loads that library on startup.
- Stamp click opens StampPicker with loaded stamp names plus Import; choosing or importing sets StampSource and then activates the Stamp tool.
- Placement, selection, resize, rotate, and ExitToIdle are unchanged after a stamp is chosen.
