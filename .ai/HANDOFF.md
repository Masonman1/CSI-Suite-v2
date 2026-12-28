Success: Join selected text fragments by the visual gap, not by always inserting a space.
Files: src/Libs/PdfViewer.Tests/TextSelectionJoinTests.cs, src/Libs/PdfViewer/Surface/TextSelection.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- Same-line fragments concatenate with no space when the visual gap is at most half the wider fragment's average glyph width.
- A larger same-line gap still inserts one space; a new line still inserts a newline.
- Selection bands remain one band per fragment.
