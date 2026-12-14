Success: Add tight crop execution to PdfViewerControl.
Files: src/Libs/PdfViewer/PdfLibrary.cs, src/Libs/PdfViewer/PdfPageCropper.cs, src/Libs/PdfViewer/PdfPageRenderer.cs, src/Libs/PdfViewer/PdfViewerControl.xaml.cs, src/Libs/PdfViewer.Tests/PdfCropTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: none
Notes for next session:
- CreateCroppedPdf uses page space at zoom 1. CropConfirmed is still the rectangle. CropCompleted is the bytes.
- Rotated pages throw. PdfViewerControl remains the only public type.
- ConfirmCrop builds the PDF before it clears the rectangle.
