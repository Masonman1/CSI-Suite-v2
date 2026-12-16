Success: Add Arrow as a line end-style markup with editable properties.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowViewModelTests.cs, src/Apps/PdfViewer.App/IPdfHostShell.cs, src/Apps/PdfViewer.App/MainWindow.xaml, src/Apps/PdfViewer.App/MainWindow.xaml.cs, src/Apps/PdfViewer.App/MainWindowViewModel.cs, src/Libs/PdfViewer.Tests/MarkupArrowTests.cs, src/Libs/PdfViewer.Tests/MarkupEditTests.cs, src/Libs/PdfViewer.Tests/MarkupPropertyTests.cs, src/Libs/PdfViewer/ArrowEnd.cs, src/Libs/PdfViewer/ArrowFigure.cs, src/Libs/PdfViewer/MarkupDefaults.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/MarkupPropertyBar.xaml, src/Libs/PdfViewer/MarkupPropertyBar.xaml.cs, src/Libs/PdfViewer/MarkupPropertySurface.cs, src/Libs/PdfViewer/MarkupSession.cs, src/Libs/PdfViewer/MarkupTools.cs, src/Libs/PdfViewer/PdfMarkup.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- Set arrow ends, style, and size, restart the app, and confirm the arrow tool defaults are restored.
- Edit takes an optional filter. Arrow ends, style, and size pass an arrow filter. Color, thickness, and opacity still edit the whole selection.
- Hit-testing and handles use the line body. Arrowheads are drawn only for MarkupKind.Arrow.
