Success: Window placement owner and async fixes
Files: .ai/HANDOFF.md, .ai/STATUS.md, src/Apps/PdfViewer.App/App.xaml.cs, src/Apps/PdfViewer.App/MainWindow.xaml.cs, src/Apps/Playground.App/App.xaml.cs, src/Apps/Playground.App/MainWindow.xaml.cs, src/Libs/Common.UI/RelayCommand.cs, src/Libs/Common.UI/WindowPlacementSave.cs
Deviation: none
Notes for next session:
- Close-save lives in Common.UI.WindowPlacementSave.SaveAsync. Each Closed handler awaits that task and supplies its own report callback.
- App startup work runs in the Startup handler OnStarted. There is no OnStartup override.
- RelayCommand.Execute is void. A faulted or canceled task is surfaced with GetResult when the task completes.
