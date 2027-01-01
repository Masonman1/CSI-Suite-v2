Success: Tools: ND2012 - rename SlopStatic Command/Scan to SlopStaticCommand/SlopStaticScan.
Files: src/Tools/SlopStatic.Tests/ScanTests.cs, src/Tools/SlopStatic/Command.cs, src/Tools/SlopStatic/Program.cs, src/Tools/SlopStatic/Scan.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: ArchScanner.Command and ArchScanner.Scan are kept and file names are unchanged; ContinuousViewTests.ShowOneFullPage_from_continuous_raises_page_changed_after_the_page_is_fitted_and_rendered remains a known pre-existing failure.
Notes for next session:
- ND2012 pairs were ArchScanner.Command/SlopStatic.Command and ArchScanner.Scan/SlopStatic.Scan; only the SlopStatic types were renamed.
- SlopStatic files remain Command.cs and Scan.cs; Program and ScanTests now call SlopStaticCommand and SlopStaticScan.
- ArchScanner.Command and ArchScanner.Scan keep their original names.
