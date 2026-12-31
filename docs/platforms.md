# Platforms

What runs where. Every statement here comes from the project files and code of this repository or from the documentation of the library it concerns, and each one says which. Where something has not been run, the page says so.

## What each package declares

| Package | Kind | Platform declarations in the project file |
| :--- | :--- | :--- |
| `Klyroo.Stack.Core` | Class library, `net10.0` and `net11.0` | `IsAotCompatible` and `IsTrimmable` are `true`. No platform restriction: it runs wherever .NET 10 or 11 runs |
| `Klyroo.Stack` | Razor class library, `net10.0` and `net11.0` | `IsTrimmable` is `true`. `SupportedPlatform` lists `browser`, `ios`, `android`, `maccatalyst` and `windows`. `IsAotCompatible` is not set |
| `Klyroo.Stack.Mcp` | `dotnet` tool, `net10.0` | `RollForward` is `Major`, so a newer installed runtime runs it |
| `Klyroo.Templates` | Template pack | Not a library |

The libraries that the meta-packages reference declare their own settings. Every `.Core` project of the ten headless libraries sets `IsAotCompatible` and `IsTrimmable` and has no package or framework reference. Their Blazor packages set `IsTrimmable` and list the same five supported platforms, except `Klyroo.UI`, which lists `browser` only in its project file. That difference does not stop Klyroo.UI from running in a MAUI `BlazorWebView`, which hosts web content, but it is why the status table below comes from its documentation and not from the declaration.

## Render modes

The meta-package carries no render-mode code of its own. What it registers works in the modes that Klyroo.UI documents:

| Mode | Status |
| :--- | :--- |
| Static SSR | Documented as supported by Klyroo.UI. Components that need a .NET event handler (`OnClick` on `KlyButton`) do nothing until the page is interactive, so use `Href` or a form post on static pages. |
| Interactive Server | Verified when this documentation was written: the tutorial app of [Getting started](getting-started.md) prerenders and serves with `AddInteractiveServerComponents()`. |
| WebAssembly | Documented as supported by Klyroo.UI. The documentation site in `site/` runs a WebAssembly client. Register the stack in the server and in the client with the same options. |
| Auto | Documented as supported by Klyroo.UI; same registration rule as WebAssembly. |

In a mode with a WebAssembly client, call `AddKlyrooStack()` in both `Program.cs` files, ideally through one shared method (see [the guide](guides.md#share-options-between-the-server-and-the-webassembly-client)). If the server and the client register different options, components change appearance when the client takes over.

For static server rendering that reads the user's time zone (data lists cut days in the user's zone), the site registers `AddKlyrooServer()` from the `Klyroo.UI.Server` package. `Klyroo.Stack` does not include that package: add it when you render data lists statically.

## Native .NET MAUI

Eight repositories provide native .NET MAUI view projects in C# (no WebView, no Blazor) for Android, iOS, Mac Catalyst and Windows: [`Klyroo.UI.Maui`](https://github.com/Klyroo/klyroo-ui/tree/main/src/Klyroo.UI.Maui), [`Klyroo.Table.Maui`](https://github.com/Klyroo/klyroo-table/tree/main/src/Klyroo.Table.Maui), [`Klyroo.Form.Maui`](https://github.com/Klyroo/klyroo-form/tree/main/src/Klyroo.Form.Maui), [`Klyroo.Charts.Maui`](https://github.com/Klyroo/klyroo-charts/tree/main/src/Klyroo.Charts.Maui), [`Klyroo.Dashboard.Maui`](https://github.com/Klyroo/klyroo-dashboard/tree/main/src/Klyroo.Dashboard.Maui), [`Klyroo.Display.Maui`](https://github.com/Klyroo/klyroo-display/tree/main/src/Klyroo.Display.Maui), [`Klyroo.Spreadsheet.Maui`](https://github.com/Klyroo/klyroo-spreadsheet/tree/main/src/Klyroo.Spreadsheet.Maui) and [`Klyroo.Guides.Maui`](https://github.com/Klyroo/klyroo-guides/tree/main/src/Klyroo.Guides.Maui). Each native project is built and unit-tested by its repository's `.github/workflows/maui.yml` workflow, and the [native sample](https://github.com/Klyroo/klyroo-ui/tree/main/samples/Klyroo.Maui.Native) references the native UI project from source.

## .NET MAUI Blazor Hybrid

For Razor components in a `BlazorWebView`, use the same Blazor UI library as on the web. The `Klyroo.UI.Blazor` package project brings in `Klyroo.UI`, which is already included when using Klyroo.Stack.

`Klyroo.Stack` declares the four MAUI platforms, and the `klyroo-maui` template registers it in `MauiProgram.cs`:

```csharp
using Klyroo.Stack;

builder.Services.AddMauiBlazorWebView();
builder.Services.AddKlyrooStack();
```

The Klyroo.UI documentation (the summary that this repository's `llms.txt` serves) states the current status:

- Android has been tested on an emulator.
- iOS 17 or later and macOS (Mac Catalyst 17) have been started in the iPhone simulator and on a Mac, and checked in pictures of four pages. Touch, typing and VoiceOver are untested there, and nothing has run on a real iPhone.
- Windows: the sample app starts, and the same four pages were checked in pictures. Clicks, typing and screen readers are untested there.
- Android TV is experimental and Tizen is not supported.
- The local image optimizer of Klyroo.UI is web only.

None of it was run on a MAUI target while this page was written: the MAUI workloads for the iOS and Mac Catalyst targets were not available on the machine.

The `klyroo-maui` template is a complete MAUI Blazor Hybrid app built on the .NET `maui-blazor` template: `App`, a `MainPage` that hosts the `BlazorWebView` with a `HeadOutlet` root component for `KlyHead`, a layout with `KlyApp`, `KlyFormProvider` and `KlyFilePreviewProvider` (see [the guide](guides.md#open-a-form-or-a-file-preview-in-the-maui-template)), an `index.html` that loads the Klyroo stylesheets and an `app.css`, the platform folders, and an icon and splash screen. It targets `net10.0-android` (or `net11.0-android` with `--Framework net11.0`), plus the iOS and Mac Catalyst targets outside Linux and a Windows target on Windows, like the .NET template. A generated project was built for Android on both frameworks, and its shell ran on an Android 16 emulator with .NET 11; the other targets need their workloads and were not built.

A web view on Android covers the whole screen by default, under the status bar and behind the keyboard. The template sets `SafeAreaEdges="All"` in `MainPage.xaml`, which keeps the page between the system bars, and the `Resize` keyboard mode in `App.xaml.cs`, which makes the page smaller while the keyboard is open. In an app of your own you need both. Set the mode in `App`: MAUI replaces a `WindowSoftInputMode` of `MainActivity`.

## NativeAOT and trimming

- **`Klyroo.Stack.Core` and the `.Core` engines** are marked `IsAotCompatible` and `IsTrimmable`. CI builds each `src/*.Core` project of this repository with `EnableAotAnalyzer` and `EnableTrimAnalyzer`, and the `klyroo-headless` template was published with `PublishAot` on linux-x64 and ran: it executes a query, a spreadsheet import, a CSV preview, a form controller, a KPI format and an undo stack from one native binary.
- **`Klyroo.Stack`** is `IsTrimmable` but not declared AOT compatible. Blazor apps are not NativeAOT-published; the trimming flag matters for the trimmed WebAssembly build.
- **Headless schemas.** The `klyroo-headless` template builds a `DataListSchema` from Klyroo.Query, a typed `SpreadsheetSchema` and a typed `FormSchema` and runs them under `PublishAot`, so those paths work in a native binary: the schemas read the members of your own classes through expressions that are never compiled. `Klyroo.Form.DataAnnotations` is trim-safe but not NativeAOT-safe, since it reads attributes by reflection. For the rest of the API, see the repository of each library.

## .NET 11 & C# 15 highlights

All 13 Klyroo repositories target `.NET 11` (`net11.0`) and C# 15 (`LangVersion=latest`):

- **C# 15 closed hierarchies** on `DataListFilterNode`, `FilterValue`, `DataListPaging` (`Klyroo.Query.Core`) and `AgentValue`, `AgentRecord`, `AgentToolResult` (`Klyroo.Agent.Core`) for compile-time exhaustive `switch` expressions across assembly boundaries.
- **Blazor 11 compliance**: every Razor component and template builds cleanly with `TreatWarningsAsErrors` against Blazor 11 analyzers (`BL0012`–`BL0016`), async `EditContext.ValidateAsync()`, and `<BasePath />` in the web templates generated with `--Framework net11.0` (`net10.0` gets `<base href="/" />`).
- **.NET 11 Zstandard & Runtime Async**: `Klyroo.Stack.Site` enables `ZstandardCompressionProvider` alongside Brotli/Gzip, `Klyroo.Hotkey` negotiates `DecompressionMethods.All` (including Zstandard), and pure CoreCLR/NativeAOT server & CLI hosts (`Klyroo.UI.Server`, `Klyroo.UI.Images.Local`, `Klyroo.Stack.Mcp`, `Klyroo.Stack.Site`, `klyroo-headless`) enable .NET 11 Runtime Async (`runtime-async=on`).
- **.NET MAUI 11**: all eight native `.Maui` libraries and `klyroo-maui` target `net10.0-*` and, for the libraries, `net11.0-*` too, with CoreCLR by default on Android/iOS/Mac Catalyst.

## Limitations

- The meta-package does not include `Klyroo.Query.EntityFrameworkCore`, `Klyroo.UI.Server`, `Klyroo.UI.Images`, `Klyroo.Form.DataAnnotations`, `Klyroo.Agent.AI`, `Klyroo.Agent.Chat` or the optional server-side [`Klyroo.Hotkey`](hotkey.md) library.
- The MCP server runs on the .NET runtime, not as a native binary.
- The tool and the templates require the .NET 10 runtime or newer.
