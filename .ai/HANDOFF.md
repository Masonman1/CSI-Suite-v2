Success: Polish the Highlight tool to match Bluebeam behavior.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Libs/PdfViewer.Tests/MarkupHighlightTests.cs, src/Libs/PdfViewer.Tests/ViewerTestHost.cs, src/Libs/PdfViewer/Assets/highlighter-cursor.png, src/Libs/PdfViewer/CursorFile.cs, src/Libs/PdfViewer/HighlightCursor.cs, src/Libs/PdfViewer/HighlightOverlay.cs, src/Libs/PdfViewer/HighlightSnap.cs, src/Libs/PdfViewer/MagnifierCursor.cs, src/Libs/PdfViewer/MarkupInk.cs, src/Libs/PdfViewer/MarkupMode.cs, src/Libs/PdfViewer/MarkupOverlay.cs, src/Libs/PdfViewer/MarkupSession.cs, src/Libs/PdfViewer/OverlayResources.cs, src/Libs/PdfViewer/OverlayResources.xaml, src/Libs/PdfViewer/PagePlate.cs, src/Libs/PdfViewer/PdfMarkup.cs, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/PdfViewerControl.xaml.cs
Deviation: none
Notes for next session:
- One Highlight tool. Near text the cursor is the I-beam and the drag stores glyph boxes; away from text the cursor is the marker and the drag stores a free-line stroke. Both stay MarkupKind.Highlight.
- Highlight ink is drawn by HighlightOverlay behind the page image. Pure white paper pixels are transparent so glyphs stay visible at 100% opacity. The cursor asset is Assets/highlighter-cursor.png with hotspot 2,30.
- Color and opacity still come from the property bar and persist. Edits use With and Replace.
