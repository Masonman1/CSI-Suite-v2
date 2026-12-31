Last completed: Restore bookmark highlight on click and follow page changes.
Next allowed: stay on main for the next packet.
Files: src/Libs/PdfViewer.Tests/BookmarkSelectionTests.cs, src/Libs/PdfViewer/Surface/ChromeNavigationSync.cs, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml, src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs, .ai/STATUS.md, .ai/HANDOFF.md
Deviation: root cause was inactive selection brush after page focus (present since before df0a980), plus page-follow bookmark selection lost in 572c7e0; highlight now uses active colors when unfocused; page-follow picks first bookmark tagged with the visual page and keeps the previous selection when none matches; verification is by BookmarkSelectionTests (host screenshots are supplementary, not evidence).
