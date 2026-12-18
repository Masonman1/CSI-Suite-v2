Success: MVVM composition
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App.Tests/MainWindowCloseTests.cs, src/Apps/PdfViewer.App/App.xaml.cs, src/Apps/PdfViewer.App/MainWindow.xaml.cs, src/Apps/Playground.App.Tests/MainWindowViewModelTests.cs, src/Apps/Playground.App/MainWindow.xaml.cs, src/Apps/Playground.App/MainWindowViewModel.cs
Deviation: none
Notes for next session:
- PdfViewer App creates MainWindowViewModel with the window as IPdfHostShell and assigns DataContext. The window does not construct the view model.
- Playground loads sample.pdf through MainWindowViewModel.LoadSample after markup defaults are restored. OnLoaded passes Viewer.Load.
- Startup work stays in OnStarted. There is no OnStartup override.
