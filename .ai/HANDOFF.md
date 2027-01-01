Success: Address NDepend ND1003 (Avoid methods too big, too complex).
Files: src/Libs/PdfViewer/PdfTokenReader.cs, src/Libs/PdfViewer/Surface/PageSurface.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, src/Libs/PdfViewer/Surface/TextSelection.cs, src/Tools/SlopStatic/EventFanoutScan.cs, src/Tools/SlopStatic/ForwardFlagScan.cs, src/Tools/SlopStatic/OrderCommentScan.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: SurfacePropertyBar.Show, ArchScanner Command.Execute and DiffMap.Parse were left unchanged as single-concern methods (recommend accept); SlopStatic reads HEAD, so it was run on the committed tree only; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
Notes for next session:
- Eight ND1003 methods were split into private helpers on the same types; public API is unchanged.
- SurfacePropertyBar.Show, Command.Execute, and DiffMap.Parse remain the recommend-accept ND1003 leftovers.
- OnPreviewKeyDown keeps the Ctrl+C ExternalException catch; Escape still cancels drag, then pending stroke, then ExitToIdle.
