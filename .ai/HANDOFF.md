Success: Place the Bluebeam-style navigation/view toolbar directly beneath the page canvas in PdfViewerControl. Add a resizable splitter between the outline and the canvas. Buttons are visual only with stub handlers. No status bar.
Files: src/Libs/PdfViewer/PdfViewer.csproj, src/Libs/PdfViewer/PdfViewerControl.xaml, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Outline column width is 0 until the outline is visible, then OutlinePaneWidth. MinWidth is 0. Canvas MinWidth is 180.
- Group 1 is left-aligned. Groups 2–4 are centered. PageNumber stores the textbox value and does not call ShowPage.
- Host status text is already removed. Library tests that construct PdfViewerControl still fail on the App.Foreground StaticResource because the host applies the theme.
