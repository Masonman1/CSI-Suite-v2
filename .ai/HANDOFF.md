Success: Add page-load timing diagnostic test
Files: src/Libs/PdfViewer.Tests/PageLoadTimingTests.cs, src/Libs/PdfViewer.Tests/PdfViewer.Tests.csproj, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: No production changes; test_page.pdf is linked into the test output like sample.pdf; measured page 1 show-to-Rendered bitmap about 5.5-6.0 s and vector about 18.5-20.3 s on the 4032 x 2880 DIP page that auto-selects bitmap; the test logs times only, has no time threshold, and takes about 25 s per run.
Notes for next session:
- ViewerTestHost.Open pre-renders page 1; the diagnostic loads with LoadAsync and times DocumentPane.Show until PageSurface.Rendered.
- test_page.pdf is linked from the repo root into PdfViewer.Tests output; the test reads Path.Combine(AppContext.BaseDirectory, "test_page.pdf").
- Page 1 is 4032 x 2880 DIPs, so load auto-selects bitmap; vector is selected only through DocumentSession.ToggleVectorMode before show.
