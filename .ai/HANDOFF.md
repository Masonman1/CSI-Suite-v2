Success: Exception filter tightening
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowViewModelTests.cs, src/Apps/PdfViewer.App/MainWindowViewModel.cs
Deviation: none
Notes for next session:
- IsHostFailure matches IOException, UnauthorizedAccessException, InvalidDataException, NotSupportedException, and FormatException.
- InvalidOperationException and ArgumentException propagate from the command catches. ObjectDisposedException and ArgumentNullException are outside that set, so the named exclusions are gone.
- Those catches stay on the command methods in MainWindowViewModel.
