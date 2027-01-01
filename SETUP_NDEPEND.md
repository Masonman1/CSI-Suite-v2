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

- Transitive SCA (`ND3121`): false positive. Per Jim, the machine runs Windows Desktop runtime 10.0.16, which is past the 10.0.13 fix. The advisory package is `Microsoft.WindowsDesktop.App.Runtime.win-x64` (GHSA-xq57-crx4-g373 / GHSA-pfwj-2f93-rf42, patched in 10.0.13). NDepend reports the issue on the first type (alphabetically, by `Name` across the code base) that uses a third-party assembly using that package: `PdfLibrary.Rendering.Wpf` and `Syncfusion.Shared.WPF`. Production types that use those assemblies are `MarkupColorPalette`, `PageSurface`, and `VectorPage` in `PdfViewer`; `MarkupColorPalette` is first. An assembly-level `Scope = "type"` attribute on `PdfViewer.App` does not match that type. NDepend documents that `Scope = "deep"` on an assembly means `"module namespace type method field"`, so one `[assembly: SuppressMessage("NDepend", "ND3121:SoftwareCompositionAnalysisTransitive", Scope = "deep", Justification = "False positive: Windows Desktop runtime 10.0.16 is past the 10.0.13 fix.")]` is placed in each production assembly that references those third-party assemblies directly or transitively: `src/Libs/PdfViewer/GlobalSuppressions.cs`, `src/Apps/PdfViewer.App/GlobalSuppressions.cs`, `src/Apps/Playground.App/GlobalSuppressions.cs`, and `src/Apps/PdfViewer.ThumbnailRenderer/GlobalSuppressions.cs`.

## Suppressions

No `.ndproj`, `.ndrules`, or `.ndsettings` file is committed. Per-issue suppressions use `[SuppressMessage("NDepend", "ND####:ExplicitId", Justification = "...")]` on the flagged type, method, or field. `SuppressMessageAttribute` is `[Conditional("CODE_ANALYSIS")]`, so `Directory.Build.props` defines `CODE_ANALYSIS` for every project. That keeps the attributes in compiled IL. It adds metadata only and does not change runtime behavior.

NDepend reads those attributes only when `CODE_ANALYSIS` is defined and the matching assemblies are analyzed.

### Whole-rule disables (local NDepend project)

Whole-rule disabling is done in Jim's local NDepend project, because no settings file is committed:

1. Open the NDepend project attached to `CSI.Suite.sln` in Visual NDepend, or in Visual Studio choose NDepend > Queries and Rules Explorer.
2. Uncheck each of these rules:
   - ND1807 Avoid public methods not publicly visible
   - ND1803 Types that could be declared as private, nested in a parent type
   - ND1006 Avoid methods potentially poorly commented
   - ND2003 Abstract base class should be suffixed with 'Base'
   - ND2017 Properties and fields that represent a collection of items should be named Items.
3. Save the `.ndproj`. Do not commit the license key.

The same disable can be done by modifying or removing the concerned XML element within the local `.ndproj` or `.ndrules` file.

### Per-issue suppressions

Each justification below is the same one-line text used on the attribute.

- ND1903 `SurfaceText` (`src/Libs/PdfViewer/Surface/SurfaceText.cs`): False positive: readonly struct with init-only members.
- ND1108 `SurfaceText` (`src/Libs/PdfViewer/Surface/SurfaceText.cs`): False positive: readonly struct did not become mutable.
- ND1903 `SurfaceStroke` (`src/Libs/PdfViewer/Surface/SurfaceStroke.cs`): False positive: readonly struct with init-only members.
- ND1108 `SurfaceStroke` (`src/Libs/PdfViewer/Surface/SurfaceStroke.cs`): False positive: readonly struct did not become mutable.
- ND2014 `Playground.App.App` (`src/Apps/Playground.App/App.xaml.cs`): WPF Application class named App in namespace Playground.App.
- ND2014 `PdfViewer.App.App` (`src/Apps/PdfViewer.App/App.xaml.cs`): WPF Application class named App in namespace PdfViewer.App.
- ND1301 `SurfaceHostWindow` (`src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs`): Host window owns disposable chrome whose lifetime matches the window.
- ND2209 `ThemeManager.ThemePackUri` (`src/Libs/Common.UI/ThemeManager.cs`): Pack URI strings are WPF resource paths, not System.Uri values.
- ND2209 `ThemeManager.PropertyBarPackUri` (`src/Libs/Common.UI/ThemeManager.cs`): Pack URI strings are WPF resource paths, not System.Uri values.
- ND1207 `PersistenceFault` (`src/Libs/Common.Core/PersistenceFault.cs`): Callers use the static Is helper; the type is not constructed.
- ND2500 `StaScheduler` constructor (`src/Libs/PdfViewer/Surface/StaScheduler.cs`): single STA thread owner for PDFium/WPF bitmap work, with IsBackground=true.
- ND2500 `ThumbnailQueue.Begin` (`src/Libs/PdfViewer/Surface/ThumbnailQueue.cs`): long blocking per-page loop on a dedicated background thread at BelowNormal priority, cancelled on dispose; Task.Run would pin a pool thread per document and drop the priority.
- ND1004 `ChromeState` constructor (`src/Libs/PdfViewer/Surface/ChromeState.cs`): distinct injected chrome controls and layout.
- ND1004 `ToolStripHighlight` constructor (`src/Libs/PdfViewer/Surface/ToolStripHighlight.cs`): distinct injected tool-strip buttons.
- ND1004 `SurfacePropertyBar` constructor (`src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs`): distinct injected property bars, commit, view, and callbacks.
- ND1004 `CalloutPropertyBar.Attach` (`src/Libs/PdfViewer/Surface/CalloutPropertyBar.xaml.cs`): distinct injected property-change callbacks.
- ND1004 `TextBoxPropertyBar.Attach` (`src/Libs/PdfViewer/Surface/TextBoxPropertyBar.xaml.cs`): distinct injected property-change callbacks.
- ND1003 `SurfacePropertyBar.Show` (`src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs`): single-concern method that shows the active tool's property bar.
- ND1003 `Command.Execute` (`src/Tools/ArchScanner/Command.cs`): single-concern ArchScanner command entry.
- ND1003 `DiffMap.Parse` (`src/Tools/ArchScanner/DiffMap.cs`): single-concern unified-diff parser.
- ND1003 `DeadCodeRule.Walk` (`src/Tools/ArchScanner/DeadCodeRule.cs`): single-concern unreachable-statement walker.
- ND1000 `SurfaceHostWindow` (`src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs`): single-concern host window owner.
- ND1000 `DocumentPane` (`src/Libs/PdfViewer/Surface/DocumentPane.cs`): single-concern document pane owner.
- ND1000 `SurfacePageView` (`src/Libs/PdfViewer/Surface/SurfacePageView.cs`): single-concern page view owner.
- ND1000 `PageSurface` (`src/Libs/PdfViewer/Surface/PageSurface.cs`): single-concern page surface owner.
- ND1000 `DocumentPaneLayout` (`src/Libs/PdfViewer/Surface/DocumentPaneLayout.cs`): single-concern pane layout owner.
- ND1000 `DocumentSession` (`src/Libs/PdfViewer/Surface/DocumentSession.cs`): single-concern document session owner.
- ND1000 `PagesPanel` (`src/Libs/PdfViewer/Surface/PagesPanel.cs`): single-concern pages panel owner.
- ND1000 `SurfacePropertyBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyBar.cs`): single-concern property bar owner.
- ND1000 `PdfTokenReader` (`src/Libs/PdfViewer/PdfTokenReader.cs`): single-concern PDF token reader owner.
- ND1000 `SurfacePropertyView` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): single-concern property view owner.
- ND1000 `SurfaceMarkupFile` (`src/Libs/PdfViewer/Surface/SurfaceMarkupFile.cs`): single-concern markup file owner.
- ND1000 `ContinuousPresentation` (`src/Libs/PdfViewer/Surface/ContinuousPresentation.cs`): single-concern continuous presentation owner.
- ND3121 `PdfViewer`, `PdfViewer.App`, `Playground.App`, and `PdfViewer.ThumbnailRenderer` assemblies (`src/Libs/PdfViewer/GlobalSuppressions.cs`, `src/Apps/PdfViewer.App/GlobalSuppressions.cs`, `src/Apps/Playground.App/GlobalSuppressions.cs`, `src/Apps/PdfViewer.ThumbnailRenderer/GlobalSuppressions.cs`): False positive: Windows Desktop runtime 10.0.16 is past the 10.0.13 fix.
- ND1701 `PdfPageRenderer.Load` (`src/Libs/PdfViewer/PdfPageRenderer.cs`): test seam (PdfPageRendererTests).
- ND1701 `CalloutMarkup.LeaderEnd` (`src/Libs/PdfViewer/Surface/CalloutMarkup.cs`): test seam (SurfaceTests).
- ND1701 `DocumentPane.ToggleMode` (`src/Libs/PdfViewer/Surface/DocumentPane.cs`): test seam (ContinuousViewTests).
- ND1701 `DocumentPane.RenderContinuousResize` (`src/Libs/PdfViewer/Surface/DocumentPane.cs`): BeginInvoke method group.
- ND1701 `DocumentViewState.Snapshot` (`src/Libs/PdfViewer/Surface/DocumentViewState.cs`): public surface.
- ND1701 `DocumentViewState.Load` (`src/Libs/PdfViewer/Surface/DocumentViewState.cs`): public surface.
- ND1701 `NavigationList.Count` (`src/Libs/PdfViewer/Surface/NavigationList.cs`): test seam (ThumbnailListTests).
- ND1701 `NavigationList.Reset` (`src/Libs/PdfViewer/Surface/NavigationList.cs`): test seam (ThumbnailListTests).
- ND1701 `PageBitmap.RenderClip(byte[]...)` (`src/Libs/PdfViewer/Surface/PageBitmap.cs`): test seam (ContinuousViewTests).
- ND1701 `SurfaceHostWindow.HasNavigation` (`src/Libs/PdfViewer/Surface/SurfaceHostWindow.xaml.cs`): test seam (NavigationSessionTests).
- ND1701 `SurfacePageView.ContentCache` (`src/Libs/PdfViewer/Surface/SurfacePageView.cs`): test seam (SurfaceTests).
- ND1701 `SurfacePageView.Camera` (`src/Libs/PdfViewer/Surface/SurfacePageView.cs`): test seam (SurfaceTests).
- ND1701 `SurfacePageView.ZoomIn` (`src/Libs/PdfViewer/Surface/SurfacePageView.cs`): test seam (SurfaceTests).
- ND1701 `SurfacePageView.ZoomOut` (`src/Libs/PdfViewer/Surface/SurfacePageView.cs`): test seam (SurfaceTests).
- ND1701 `SurfaceToolDefaults.SetThicknessAsync` (`src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs`): test seam (SurfaceTests).
- ND1701 `SurfaceToolDefaults.SetFontSizeAsync` (`src/Libs/PdfViewer/Surface/SurfaceToolDefaults.cs`): test seam (SurfaceTests).
- ND1701 `TextStyleMarkup.ApplyStyle` (`src/Libs/PdfViewer/Surface/TextStyleMarkup.cs`): ITextEdit implementation.
- ND1701 `ViewportPages.Extent` (`src/Libs/PdfViewer/Surface/ViewportPages.cs`): public surface.
- ND1208 `DocumentPane.EndRender` (`src/Libs/PdfViewer/Surface/DocumentPane.cs`): reflection test seam.
- ND1208 `SinglePagePresentation.LocalHorizontal` (`src/Libs/PdfViewer/Surface/SinglePagePresentation.cs`): public surface.
- ND1208 `SurfacePropertyCommit.HighlightAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.HighlightOpacityAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.FillAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.ScallopAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.ArrowSizeAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.InvertAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.RectangleAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.TextBorderAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.BorderThicknessAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.TextStyleAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.StrokeAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.TextAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyCommit.CalloutAsync` (`src/Libs/PdfViewer/Surface/SurfacePropertyCommit.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewHighlight` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewFill` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewScallop` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewArrowSize` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewCloudRectangle` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewInvert` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewTextBorder` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewBorderThickness` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsTypewriterBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsTextBoxBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsShapeBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsRectCloudBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsCalloutBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsHighlightBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.ShowsStrikeBar` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewTextStyle` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewText` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewCallout` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `SurfacePropertyView.TryViewStroke` (`src/Libs/PdfViewer/Surface/SurfacePropertyView.cs`): public surface.
- ND1208 `ThumbnailRendererClient.Render` (`src/Libs/PdfViewer/Surface/ThumbnailRendererClient.cs`): public surface.
