Success: Small mechanical fixes
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/Common.UI/Themes/Theme.xaml, src/Libs/PdfViewer/CalloutMarkup.cs, src/Libs/PdfViewer/CursorFile.cs, src/Libs/PdfViewer/MarkupHandles.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/OverlayResources.cs, src/Libs/PdfViewer/OverlayResources.xaml, src/Libs/PdfViewer/PagePlate.cs, src/Libs/PdfViewer/PdfCrossReference.cs, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/StampMarkup.cs
Deviation: none
Notes for next session:
- CursorFile.Write disposes its BinaryWriter with leaveOpen: true. Callers still own the stream.
- Pane tab underline is App.PaneTabBorder. Navigation separators use App.SeparatorWidth. The page plate fill is Overlay.PageFill.
- Box handles are MarkupHandles.IsBoxHandle. StampMarkup has no HasHandle method.
