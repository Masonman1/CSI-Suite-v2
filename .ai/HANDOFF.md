Success: DocumentTabStrip owns the quiet decision
Files: src/Libs/PdfViewer/Surface/DocumentTabStrip.cs, src/Libs/PdfViewer/Surface/DocumentPane.cs, .ai/HANDOFF.md, .ai/STATUS.md
Deviation: none
Notes for next session:
- DocumentTabStrip is the only writer of its quiet flag.
- DocumentPane reports programmatic selection through BeginQuiet and EndQuiet.
- Adding, closing, and switching tabs still work; programmatic activation still does not raise Selected.
