# CSI Suite v2

CSI Suite v2 is a .NET 10 WPF solution for viewing PDF documents. It contains the PdfViewer library, two WPF hosts (PdfViewer.App and Playground.App), a thumbnail renderer process, shared libraries, and architecture-scanning tools. Playground is the minimal host used to prove the shared libraries and process. Development rules are in [AGENTS.md](AGENTS.md) and [ARCHITECTURE.md](ARCHITECTURE.md).

## Projects

| Project | Role |
|---|---|
| `src/Libs/PdfViewer` | PDF viewer library (WPF) |
| `src/Libs/Common.Core` | Shared core library |
| `src/Libs/Common.UI` | Shared WPF UI library |
| `src/Apps/PdfViewer.App` | WPF PDF viewer application |
| `src/Apps/Playground.App` | Minimal WPF host |
| `src/Apps/PdfViewer.ThumbnailRenderer` | Thumbnail renderer executable |
| `src/Tools/ArchScanner` | Architecture scanner used on diffs |
| `src/Tools/SlopStatic` | Static scan that writes `.ai/slop-static.md` |
| `*.Tests` projects | xUnit tests for the libraries, apps, and tools |

The solution file is `CSI.Suite.sln`.

## Requirements

- Windows
- .NET 10 SDK
- WPF (the apps and viewer libraries target `net10.0-windows`)
- Syncfusion WPF components are used by the viewer. The license key is read from the `SYNCFUSION_LICENSE_KEY` environment variable. If that variable is empty, registration is skipped. Set your own Syncfusion license key in that environment variable; no key is stored in this repository.

## Build and run

From the repository root:

```powershell
dotnet build CSI.Suite.sln
dotnet run --project src/Apps/PdfViewer.App
dotnet run --project src/Apps/Playground.App
dotnet test CSI.Suite.sln
```

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE).

## Analyzed with NDepend

[![NDepend](https://www.ndepend.com/assets/img/ndepend-logo-250x75.png)](https://www.ndepend.com)
