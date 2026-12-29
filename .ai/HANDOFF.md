Success: Restore crop rewrite to boxes plus one clip.
Files: src/Libs/PdfViewer/PdfCropRewrite.cs, src/Libs/PdfViewer.Tests/CropGestureTests.cs, src/Libs/PdfViewer.Tests/CropRewriteClipTests.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: AGENTS.md and ARCHITECTURE.md have no crop-rewrite paragraph, so the packet was treated as the design; the imported page is resized with MediaBox/CropBox instead of an FPDFPageNew page, because a blank new page would need the removed object move; the cropped page keeps the original user-space origin (for example 80,680) rather than 0,0; /Rotate is not handled, same as before; crop tests changed only where they asserted the walk.
Notes for next session:
- PdfCropRewrite remains the only rewrite owner: import the page, set MediaBox and CropBox to the crop rectangle, insert one clip, generate content once.
- The crop rectangle stays in PDF user space; objects are not walked, removed, or translated.
- CropGestureTests and CropRewriteClipTests no longer assert object removal or a 0,0 origin.
