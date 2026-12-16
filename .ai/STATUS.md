Last completed: On `refactor/tool-strategy`, make `PagePane` the sole owner of its interaction state. Zoom, offsets, continuous flag, and view-history stacks live only on the pane. Tools call pane methods. Dual paths between public setters and pane methods are collapsed while the public primary-pane contract stays intact. Observable behavior is unchanged.
Next allowed: Leave rendering, crop, markup, outline, and the public CurrentPage/Zoom contract unchanged.
Files: src/Libs/PdfViewer/PagePane.cs, src/Libs/PdfViewer/PanTool.cs, src/Libs/PdfViewer/ContinuousScrollTool.cs, src/Libs/PdfViewer/ContinuousPane.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
