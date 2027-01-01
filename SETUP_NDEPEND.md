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
