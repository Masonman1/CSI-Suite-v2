# NDepend open-source setup

## License terms

Source: https://www.ndepend.com/open-source

- The repository must be public and released under an open-source license.
- Display the NDepend logo, linked to https://www.ndepend.com, in the README or on the project website for as long as the license is used.
- Use the free license only for this open-source project. It is valid for one year and can be renewed annually if the conditions are still met.
- Before using NDepend for commercial or private work, stop using the free license: uninstall NDepend, do not use it on that code, or obtain a paid license.

## Checklist

- [x] Chose the MIT license.
- [x] Added `LICENSE` with `Copyright (c) 2026 Jim Clark`.
- [x] Added `README.md` with the linked NDepend logo.
- [x] Appended NDepend ignore rules to `.gitignore`.
- [x] Scanned full Git history (all branches; there are no tags).
- [x] Purged the confidential `test_page.pdf` from `main` history and replaced it with a generated synthetic sample sheet.
- [ ] Make Masonman1/CSI-Suite-v2 public after the rewritten history is pushed and the old commit that added the drawing is no longer reachable.
- [ ] Email NDepend only after the repository is public and the README logo is visible. Do not send that email from this setup.

## README snippet

Markdown:

```markdown
[![NDepend](https://www.ndepend.com/assets/img/ndepend-logo-250x75.png)](https://www.ndepend.com)
```

HTML:

```html
<a href="https://www.ndepend.com"><img src="https://www.ndepend.com/assets/img/ndepend-logo-250x75.png" width="250" height="75" alt="NDepend"></a>
```

## .gitignore

These lines were appended under `# NDepend`:

```gitignore
# NDepend
NDependOut/
*.ndar
VisualNDependOptions.xml
```

Keep the .ndproj project file, and any .ndrules or .ndsettings files it references, under version control if desired. Never commit the NDepend license key.

## First run after receiving the license

1. Build from the repo root: `dotnet build CSI.Suite.sln -c Debug` (or `-c Release`). Output goes to each project's `bin\<Configuration>\<TargetFramework>\`, with `win-x64\` below that for some projects.
2. Unzip NDepend into a private folder outside the repo (not Program Files) and activate it with the license NDepend sends.
3. Start VisualNDepend.exe, choose to analyze Visual Studio solutions and projects, and select CSI.Suite.sln. Alternatively, open the solution in Visual Studio with the NDepend extension and choose NDepend > Attach new NDepend project to current Visual Studio solution. Attaching it creates an .ndproj file and modifies CSI.Suite.sln.
4. Confirm which build configuration NDepend is analyzing and keep the matching .pdb files beside the assemblies. Test projects are excluded by default; adjust the filter if you want to analyze them.
5. Run the analysis. Results and reports go to NDependOut\ next to the .ndproj file by default.

Follow AGENTS.md and ARCHITECTURE.md, and review generated changes before committing them. Stop using the free NDepend license for any commercial or private work.

## Accepted exceptions

Recorded after the ND1000 analysis at HEAD `d18d65b`. These remaining critical items are accepted with no production code change. The NDepend critical list is cleared by prior fixes plus these accepted exceptions.

### ND2500 — Avoid creating threads explicitly

- `StaScheduler` (`src/Libs/PdfViewer/Surface/StaScheduler.cs`): single STA thread owner for PDFium/WPF bitmap work, with `IsBackground=true`.
- `ThumbnailQueue.Begin` (`src/Libs/PdfViewer/Surface/ThumbnailQueue.cs`): long blocking per-page loop on a dedicated background thread at `BelowNormal` priority, cancelled on dispose; `Task.Run` would pin a pool thread per document and drop the priority.

### ND1004 — Avoid methods with too many parameters

Each signature takes distinct injected controls or callbacks; bundling them would only hide the count.

- `ChromeState` ctor (`src/Libs/PdfViewer/Surface/ChromeState.cs`): distinct injected chrome controls and layout.
- `ToolStripHighlight` ctor (`src/Libs/PdfViewer/Surface/ToolStripHighlight.cs`): distinct injected tool-strip buttons.
- `SurfacePropertyBar` ctor (`src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs`): distinct injected property bars, commit, view, and callbacks.
- `CalloutPropertyBar.Attach` (`src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml.cs`): distinct injected property-change callbacks.
- `TextBoxPropertyBar.Attach` (`src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs`): distinct injected property-change callbacks.

### ND1003 — Avoid methods too big, too complex

These methods remain single-concern.

- `SurfacePropertyBar.Show` (`src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs`): single-concern method that shows the active tool's property bar.
- `Command.Execute` (`src/Tools/ArchScanner/Command.cs`): single-concern ArchScanner command entry.
- `DiffMap.Parse` (`src/Tools/ArchScanner/DiffMap.cs`): single-concern unified-diff parser.

### ND1000 — Avoid types too big

These types are single-concern owners. The list was derived from source-line counts and may need re-confirming against the next NDepend report.

- `SurfaceHostWindow` (`src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs`): single-concern host window owner.
- `DocumentPane` (`src/Libs/PdfViewer/Surface/DocumentPane.cs`): single-concern document pane owner.
- `SurfacePageView` (`src/Libs/PdfViewer/Surface/SurfacePageView.cs`): single-concern page view owner.
- `PageSurface` (`src/Libs/PdfViewer/Surface/PageSurface.cs`): single-concern page surface owner.
- `DocumentPaneLayout` (`src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs`): single-concern pane layout owner.
- `DocumentSession` (`src/Libs/PdfViewer/Surface/DocumentSession.cs`): single-concern document session owner.
- `PagesPanel` (`src/Libs/PdfViewer/Surface/PagesPanel.cs`): single-concern pages panel owner.
- `SurfacePropertyBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs`): single-concern property bar owner.
- `PdfTokenReader` (`src/Libs/PdfViewer/PdfTokenReader.cs`): single-concern PDF token reader owner.
- `SurfacePropertyView` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): single-concern property view owner.
- `SurfaceMarkupFile` (`src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs`): single-concern markup file owner.
- `ContinuousPresentation` (`src/Libs/PdfViewer/Surface/ContinuousPresentation.cs`): single-concern continuous presentation owner.

### ND3121 — Transitive SCA

- Transitive SCA (`ND3121`): false positive. Per Jim, the machine runs Windows Desktop runtime 10.0.16, which is past the 10.0.13 fix.
