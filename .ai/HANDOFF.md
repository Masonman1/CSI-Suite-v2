Success: Reverse the default cloud scallop direction and select all property-bar text on focus or click.
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/Playground.App.Tests/SurfaceHostTests.cs, src/Libs/PdfViewer.Tests/SurfaceTests.cs, src/Libs/PdfViewer/Surface/CloudMarkup.cs, src/Libs/PdfViewer/Surface/PropertyTextSelect.cs, src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs
Deviation: none
Notes for next session:
- Cloud Invert false draws scallops outside the vertex polygon. Invert true draws them inside.
- PropertyTextSelect is the only select-all owner. SurfacePropertyBar attaches it to every property-bar text box.
- A click selects the whole value even when the box already has focus, so the next key replaces it.
