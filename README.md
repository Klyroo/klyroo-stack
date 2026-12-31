# Klyroo.Stack

The hub of the Klyroo ecosystem: one meta-package that registers every Klyroo library, an MCP server that gives coding agents the Klyroo.UI documentation, and `dotnet new` templates, for .NET developers who build Blazor and .NET MAUI Blazor Hybrid apps.

[![CI](https://github.com/klyroo/klyroo-stack/actions/workflows/ci.yml/badge.svg)](https://github.com/klyroo/klyroo-stack/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Klyroo.Stack.svg)](https://www.nuget.org/packages/Klyroo.Stack)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/klyroo/klyroo-stack/blob/main/LICENSE) [![Docs](https://img.shields.io/badge/docs-klyroo.xyz-10b981)](https://klyroo.xyz/) [![Discord](https://img.shields.io/badge/discord-join%20the%20community-5865F2?logo=discord&logoColor=white)](https://klyroo.xyz/discord/) [![Good first issues](https://img.shields.io/github/issues/Klyroo/klyroo-stack/good%20first%20issue?label=good%20first%20issues&color=7057ff)](https://github.com/Klyroo/klyroo-stack/issues?q=is%3Aopen+label%3A%22good+first+issue%22)

[![The Klyroo playground index: one section per library with the features to try and a live sample drawn by the real component](https://raw.githubusercontent.com/Klyroo/klyroo-stack/main/.github/assets/playground-light.png)](https://klyroo.xyz/playground/)

**[Documentation](https://klyroo.xyz/)** · **[Open the playground](https://klyroo.xyz/playground/)** · [Getting started](docs/getting-started.md) · [Guides](docs/guides.md) · [Contributing](CONTRIBUTING.md) · **[Discord](https://klyroo.xyz/discord/)**

Klyroo is a family of independent .NET libraries, each in its own repository with its own versions. This repository ties them together: `Klyroo.Stack` references the Blazor package of eleven libraries and registers them with one call (your own database class of Klyroo.DB takes a second one), `Klyroo.Stack.Core` does the same for their headless engines, and the templates and the MCP server start a project or an AI session with the right packages and documentation. You can use the hub, or ignore it and install one library on its own.

## Why Klyroo

Klyroo gives a Blazor or .NET MAUI app the pieces that every business screen needs, as libraries that work on their own and fit together when you use several:

- **Independent libraries that compose.** Each library has its own repository, tests and releases, and brings only what it depends on: `Klyroo.Table` comes with Klyroo.UI and Klyroo.Query, `Klyroo.Query` does not depend on Klyroo.UI, so an app that needs one list page does not carry the whole family.
- **Headless engines beside the components.** Query, DB, Table, Form, Charts, Dashboard, Display, Spreadsheet, Guides and Agent each split into a `.Core` package with no Razor or ASP.NET Core reference and a Blazor package that calls it, so the same query, database, form, import, dashboard and guide rules run in an API, a worker or a unit test, and the NativeAOT and trimming analyzers check every `.Core` project.
- **Blazor and .NET MAUI from the same rules.** The Blazor packages run in a Blazor Web App (static server rendering, Interactive Server, WebAssembly, Auto) and in a .NET MAUI Blazor Hybrid app, and seven repositories add native .NET MAUI views over the same `.Core` engines, so the rules of a form or a list live in one place for the browser and for the native app.
- **One registration call.** `AddKlyrooStack()` registers the bundled libraries in one call, taking the option callbacks of Klyroo.UI and Klyroo.Table, and the precompiled `klyroo-stack.css` styles their components, so the app needs neither Node nor a Tailwind build.
- **A project that runs before you write a line.** `klyroo-saas` and `klyroo-admin` generate a Blazor Web App with a shell, a dashboard, a filterable list, forms and read-only blocks in the interactivity mode you choose, and on every pull request a CI job generates, builds and runs them against freshly packed packages, so a change that breaks a generated app fails the build.
- **A coding agent that looks things up.** The `klyroo-stack-mcp` server answers over stdio, offline, with the components, parameters, slots and examples of Klyroo.UI and the documentation pages of every library, so Claude Code, Cursor or VS Code can read a parameter instead of inventing one.

The [playground](https://klyroo.xyz/playground/) runs each library in your browser, Klyroo.Hotkey included: the result is drawn by the real components and engines in WebAssembly on sample data, the knobs are real parameters, the C# and Razor beside the result follow them and can be copied, and the address keeps the knobs, so a link restores the view you built. Each page lists the features of its library: choosing one sets the knobs, says what it is for and what to try, and links to its guide.

## What you can build

| You want | Start with |
| :--- | :--- |
| A new Blazor app with a shell, a dashboard, a list and forms already wired | [Start a project from a template](docs/guides.md#start-a-project-from-a-template) (`klyroo-saas` or `klyroo-admin`) |
| A list page with search, filters and paging over a database | [Klyroo.Table: Query a database with EF Core](https://github.com/klyroo/klyroo-table/blob/main/docs/guides.md#query-a-database-with-ef-core) |
| A form declared from a C# model, with its validation | [Klyroo.Form: Declare a form from a C# model](https://github.com/klyroo/klyroo-form/blob/main/docs/guides.md#declare-a-form-from-a-c-model) |
| A dashboard whose blocks reload when a filter changes | [Klyroo.Dashboard: Reload when a filter changes](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/guides.md#reload-when-a-filter-changes) |
| A chart drawn from the same C# in Blazor, .NET MAUI and an SVG file | [Klyroo.Charts: Getting started](https://github.com/klyroo/klyroo-charts/blob/main/docs/getting-started.md) |
| A CSV or pasted-data import with typed, validated columns | [Klyroo.Spreadsheet: Parse typed columns and validate them](https://github.com/klyroo/klyroo-spreadsheet/blob/main/docs/guides.md#parse-typed-columns-and-validate-them) |
| A tour that shows new users around, and a getting started checklist | [Klyroo.Guides: Getting started](https://github.com/klyroo/klyroo-guides/blob/main/docs/getting-started.md) |
| Query, import and form rules in a worker or a NativeAOT binary | [Publish the headless template with NativeAOT](docs/guides.md#publish-the-headless-template-with-nativeaot) |
| An AI agent that fills your forms by field label | [Let an agent fill a form](docs/guides.md#let-an-agent-fill-a-form) |
| A coding agent that knows the Klyroo.UI API | [Connect a coding agent to the Klyroo.UI documentation](docs/guides.md#connect-a-coding-agent-to-the-klyrooui-documentation) |

## Features

- **One registration call**: `services.AddKlyrooStack()` registers Klyroo.UI, Query, Table, Form, Charts, Dashboard, Display, Spreadsheet, Guides and Agent, and accepts the option callbacks of Klyroo.UI and Klyroo.Table. Klyroo.DB comes with the package: `services.AddKlyrooDB<AppDb>()` registers the database class that you write.
- **Headless meta-package**: `Klyroo.Stack.Core` references the ten `.Core` engines, none of which depends on Razor or ASP.NET Core, and is marked `IsAotCompatible` and `IsTrimmable`.
- **Component catalog**: `KlyrooStackCatalog` maps a component or controller name such as `KlyDataList<Order>` to the library, the packages, the template short name and the agent skill that own it.
- **MCP documentation server**: the `klyroo-stack-mcp` tool answers over stdio, offline, with the components, parameters, events, slots, theme slots, example sources and guides of the Klyroo.UI version it was built with.
- **Project templates**: `Klyroo.Templates` adds four `dotnet new` templates: `klyroo-saas` and `klyroo-admin`, two Blazor Web App starters with a shell, a dashboard, a data list, forms and read-only blocks that run in Interactive Server, WebAssembly or Auto, `klyroo-headless` and `klyroo-maui`.
- **Precompiled stylesheet**: `Klyroo.Stack` ships `klyroo-stack.css`, so an app needs neither Node nor Tailwind to style the components.
- **Agent skill**: `skills/klyroo-stack/SKILL.md` routes a coding agent to the skill of each library.
- **Documentation sites**: [klyroo.xyz](https://klyroo.xyz/) is published from this README and `docs/` by `docs-site/`, with the [playground](https://klyroo.xyz/playground/) beside it. `site/` holds a separate Blazor showcase app of the ecosystem, which is not deployed and runs locally.

## Packages

| Package | Description |
| :--- | :--- |
| [`Klyroo.Stack`](https://www.nuget.org/packages/Klyroo.Stack) | Meta-package for Blazor Web and .NET MAUI Blazor Hybrid: the Blazor package of eleven libraries, `AddKlyrooStack()` and `klyroo-stack.css` |
| [`Klyroo.Stack.Core`](https://www.nuget.org/packages/Klyroo.Stack.Core) | Headless meta-package: the ten `.Core` engines and `KlyrooStackCatalog`, safe for NativeAOT and trimming |
| [`Klyroo.Stack.Mcp`](https://www.nuget.org/packages/Klyroo.Stack.Mcp) | `dotnet` tool that runs the MCP documentation server (`klyroo-stack-mcp`) |
| [`Klyroo.Templates`](https://www.nuget.org/packages/Klyroo.Templates) | `dotnet new` templates that start a project with the meta-package |

### Choosing a package

Install the hub when you want every library with one registration call, or when you start a new app. Install a single library when you only need one concern: `Klyroo.Query` has no UI dependency, and `Klyroo.Agent` depends on the `.Core` packages of Form, Dashboard and Spreadsheet but not on Klyroo.UI.

| You need | Install |
| :--- | :--- |
| Every library in a Blazor or MAUI Blazor Hybrid app | `Klyroo.Stack` |
| Query, form, dashboard, import or display logic in a console app, a worker or a NativeAOT binary | `Klyroo.Stack.Core`, or one `Klyroo.<Library>.Core` package |
| One library with its components | The `Klyroo.<Library>` package, for example `Klyroo.Table` (it brings Klyroo.UI and Klyroo.Query) |
| EF Core execution of Klyroo.Query | `Klyroo.Query.EntityFrameworkCore`, which `Klyroo.Stack` does not include |
| Server-only helpers or the image pipeline of Klyroo.UI | `Klyroo.UI.Server` and `Klyroo.UI.Images`, which `Klyroo.Stack` does not include |
| Forms that read `[Required]`, `[StringLength]`, `[Range]` and the other attributes of your models | `Klyroo.Form.DataAnnotations`, which `Klyroo.Stack` does not include |
| The agent bridge as `Microsoft.Extensions.AI` functions for an `IChatClient` | `Klyroo.Agent.AI`, which `Klyroo.Stack` does not include |
| A streaming chat for any `IChatClient`, with approvals of the agent bridge | `Klyroo.Agent.Chat`, which `Klyroo.Stack` does not include |
| Cloud browsers, human handoffs and signed webhooks from a .NET backend | [`Klyroo.Hotkey`](https://github.com/klyroo/klyroo-hotkey) (optional server-side library; see the [Hotkey integration guide](docs/hotkey.md)) |
| Live queries over client data, optimistic writes and offline storage in a Blazor, .NET MAUI or desktop app | [`Klyroo.DB`](https://github.com/klyroo/klyroo-db), or `Klyroo.DB.Core` without Blazor. Offline storage outside the browser needs `Klyroo.DB.Sqlite`, which `Klyroo.Stack` does not include |
| Your coding agent to know the Klyroo.UI API | `Klyroo.Stack.Mcp` |

## Prerequisites

To use the library in an app:

- **The .NET 10 or .NET 11 SDK**, and an app that targets `net10.0` or `net11.0`. The packages are prereleases, so every `dotnet add package` command needs `--prerelease`.
- **A Blazor app** for `Klyroo.Stack`: a Blazor Web App or a .NET MAUI Blazor Hybrid app. Interactive components need an interactive render mode (Interactive Server, WebAssembly or Auto). In a WebAssembly or Auto app, register the services in the server project and in the `.Client` project.
- **Klyroo.UI set up in the app.** `AddKlyrooStack()` registers every library, but the layout still needs the Klyroo.UI stylesheets in `<head>` and `<KlyApp>` around the body, as described in the [Klyroo.UI installation](https://github.com/klyroo/klyroo-ui#installation).
- **A browser with the native popover API**, which Klyroo.UI uses: Chrome and Edge 114, Safari 17 or Firefox 125, or later. In a .NET MAUI app, that means iOS or Mac Catalyst 17, or an Android System WebView 114 or later.
- **Network access on the first build** only if your app self-hosts web fonts (`KlyrooFont`), uses icons outside the built-in set, or compiles Tailwind (`KlyrooTailwind`): the build downloads them once and caches them under `obj/klyroo`. Node.js is not needed.
- **For the MCP server**: the .NET 10 runtime or newer, to run the `Klyroo.Stack.Mcp` .NET tool, and an MCP client (Claude Code, VS Code, Cursor...).
- **For the project templates**: `dotnet new install Klyroo.Templates`; the `klyroo-maui` template also needs the .NET MAUI workload (`dotnet workload install maui`) and the SDKs of the platforms you target.

To build this repository you need the .NET 11 SDK (a newer SDK works too, see `global.json`) and clones of `klyroo-agent`, `klyroo-charts`, `klyroo-dashboard`, `klyroo-db`, `klyroo-display`, `klyroo-form`, `klyroo-guides`, `klyroo-hotkey`, `klyroo-query`, `klyroo-spreadsheet`, `klyroo-table` and `klyroo-ui` in the same parent folder: some projects reference them by relative path (`../klyroo-agent/...`). See [Contributing](https://github.com/klyroo/klyroo-stack/blob/main/CONTRIBUTING.md).

## Installation

### The meta-package

```bash
dotnet add package Klyroo.Stack --prerelease
```

Register the libraries in `Program.cs` (or `MauiProgram.cs`), load the stylesheets, and import the namespaces you use:

```csharp
using Klyroo.Stack;

builder.Services.AddKlyrooStack();
```

```razor
<KlyColorModeScript />
<KlyCultureMeta />
<KlyThemeStyle />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.preflight.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.Stack/klyroo-stack.css"]" />
```

The three components go before the stylesheets: the first applies the stored color mode before the first paint, the second writes the culture of the request so a WebAssembly client formats like the prerender, and the third sends the theme variables. In a .NET MAUI Blazor Hybrid app, which has no server to render `<head>`, use `<KlyHead />` in the layout instead.

In an app with a WebAssembly client, call `AddKlyrooStack()` in the server and in the client `Program.cs` with the same options. [Getting started](https://github.com/klyroo/klyroo-stack/blob/main/docs/getting-started.md) walks through a complete project.

### Individual libraries

Each library has its own registration method and its own repository. `AddKlyrooTable()` also registers Klyroo.UI and Klyroo.Query, and `AddKlyrooForm()`, `AddKlyrooDashboard()`, `AddKlyrooDisplay()`, `AddKlyrooSpreadsheet()` and `AddKlyrooGuides()` also register Klyroo.UI, so you can call only the ones you use. `AddKlyrooDB<AppDb>()` takes the database class of your app, so you call it yourself with `Klyroo.Stack` too:

```bash
dotnet add package Klyroo.Table --prerelease
dotnet add package Klyroo.Form --prerelease
```

```csharp
using Klyroo.Form;
using Klyroo.Table;

builder.Services.AddKlyrooTable();
builder.Services.AddKlyrooForm();
```

Form, Dashboard, Display, Spreadsheet and Guides each ship a stylesheet to load after the Klyroo.UI ones (for example `_content/Klyroo.Form/klyroo-form.css`). Klyroo.Table on its own needs [Tailwind compiled by the build](https://github.com/klyroo/klyroo-table/blob/main/docs/getting-started.md#4-style-the-list), without Node; with `Klyroo.Stack`, `klyroo-stack.css` covers it. The headless engines install the same way: `dotnet add package Klyroo.Stack.Core --prerelease`.

### The MCP server

```bash
dotnet tool install --global Klyroo.Stack.Mcp --prerelease
claude mcp add --transport stdio klyroo -- klyroo-stack-mcp
```

The server covers the components of Klyroo.UI and the Klyroo.Table components that the documentation site describes. It also carries the documentation pages (getting started, guides, concepts, platforms, FAQ and API reference) of Klyroo.Query, DB, Table, Form, Charts, Dashboard, Display, Spreadsheet, Guides and Agent, at paths such as `/form/docs/guides`, which `search-documentation` and `get-documentation-page` read. See the [package page](https://github.com/klyroo/klyroo-stack/blob/main/src/Klyroo.Stack.Mcp/README.md) for the tools, prompts, resources, options and client configuration.

### Project templates

```bash
dotnet new install Klyroo.Templates --prerelease
```

| Short name | Creates |
| :--- | :--- |
| `klyroo-saas` | Blazor Web App for a SaaS product: a header with navigation and a color mode button, a dashboard, a filterable accounts list with a form drawer, and a usage page of read-only blocks |
| `klyroo-admin` | Blazor Web App for a back office on a database in the browser: a dashboard and reports, customers and orders to edit in place, forms, a spreadsheet import, an assistant, guided tours and changes that wait for the network. [Try it online](https://klyroo.xyz/demo/) |
| `klyroo-headless` | Console app with `PublishAot` that uses `Klyroo.Stack.Core` only |
| `klyroo-maui` | .NET MAUI Blazor Hybrid app for Android, iOS, Mac Catalyst and Windows, see [Platforms](https://github.com/klyroo/klyroo-stack/blob/main/docs/platforms.md#net-maui-blazor-hybrid) |

```bash
dotnet new klyroo-saas -n MyShop
cd MyShop
dotnet run
```

Both web templates take `--interactivity Server|WebAssembly|Auto` (Server by default). `Server` is one project; `WebAssembly` and `Auto` add a `.Client` project that holds the pages, the layout and the sample data, and a solution file. The pages show a product name written from the project name (`MyShop` becomes "My Shop"); `--product-name "Acme Cloud"` sets another. The app loads the precompiled stylesheets, so it needs neither Node nor a Tailwind build, and its own layout classes live in `wwwroot/app.css`: see [Style a generated app](https://github.com/klyroo/klyroo-stack/blob/main/docs/guides.md#style-a-generated-app) for what that means for the classes you write. [Start a project from a template](https://github.com/klyroo/klyroo-stack/blob/main/docs/guides.md#start-a-project-from-a-template) describes each page.

The templates reference the Klyroo packages at the version of the `Klyroo.Templates` package that you installed: the version is written into each template when the package is built, so a new release changes it in one place. The CI job `templates-from-local-feed` packs the thirteen repositories into a local feed, installs the templates from it, generates the templates, builds them against that feed alone, runs the web apps and publishes the headless one with NativeAOT; [Verify the templates against local packages](https://github.com/klyroo/klyroo-stack/blob/main/docs/guides.md#verify-the-templates-against-local-packages) shows the two commands that reproduce it.

The `klyroo-saas` and `klyroo-admin` templates were generated in all three interactivity modes, built against locally packed packages, run, and loaded in headless Chrome without console errors.

### Run the documentation site locally

The site in `site/` is a Blazor Web App (Interactive Server and WebAssembly). It references the sibling repositories by relative path, so clone `klyroo-ui`, `klyroo-query`, `klyroo-db`, `klyroo-table`, `klyroo-form`, `klyroo-charts`, `klyroo-dashboard`, `klyroo-display`, `klyroo-spreadsheet`, `klyroo-guides`, `klyroo-agent` and `klyroo-hotkey` next to this repository, then:

```bash
dotnet run --project site/Klyroo.Stack.Site
```

The site also hosts live demos of templates as child processes. Set `Klyroo__Templates__Enabled=false` to start it without them.

### The playground

`playground/Klyroo.Playground` is a standalone Blazor WebAssembly app with one interactive page per library (`/ui/`, `/query/`, `/db/`, `/table/`, `/form/`, `/charts/`, `/dashboard/`, `/display/`, `/spreadsheet/`, `/guides/`, `/agent/`, `/hotkey/`) and an index. The result is drawn by the real components and engines running in the browser on sample data, the knobs are real parameters of the library, the code beside the result follows the knobs and can be copied, and the knobs and the state of the lists are kept in the address, so a link restores a view. Each page starts with the features of the library (`Shell/Tours.cs`): a feature is a link that sets the knobs, with what it does, what to try, the types behind it and its guide. It needs no server. Publish it for GitHub Pages with:

```bash
build/publish-playground.sh <out-dir> [base-path]   # base-path defaults to /playground/
python3 -m http.server 8000 --directory <parent-of-out-dir>
```

The script writes the app, the HTML of each page (`build/Klyroo.Playground.Prerender` draws them once with the same components, so a visitor reads the page while WebAssembly starts behind it), a `404.html` that restores the route on GitHub Pages (a deep link such as `/playground/table/?q=ada` lands on it, since Pages has no server routes) and `.nojekyll`. The documentation sites link to it from their header and from the home page of each library (`playground` in `docs-site/Klyroo.Docs.Site/libraries.yml`).

### The demo of the admin template

`demo/Klyroo.Demo` builds the pages of the `klyroo-admin` template, from the files of the template itself, into a standalone Blazor WebAssembly app: [klyroo.xyz/demo](https://klyroo.xyz/demo/). It adds a bar at the top and nothing else, so a change of the template is a change of the demo. Publish it the way you publish the playground:

```bash
build/publish-demo.sh <out-dir> [base-path]   # base-path defaults to /demo/
```

## Quick start

Headless first. `Klyroo.Stack.Core` brings the query engine of Klyroo.Query, so you can filter, sort and page data without any UI:

```csharp
using Klyroo.Query;
using Klyroo.Stack;

var module = KlyrooStackCatalog.ResolveComponentModule("KlyDataList<Product>")!;
Console.WriteLine($"{module.Name}: {module.CorePackage} + {module.UiPackage}");

var schema = DataListSchema.For<Product>(s => s
    .RowKey(p => p.Id)
    .Search(p => p.Name)
    .Field(p => p.Name, f => f.Key("name").Sortable())
    .Field(p => p.Price, f => f.Key("price").Sortable()));

var request = new DataListRequest(
    DataListPaging.Offset.ForPage(1, 10),
    [new DataListSort("price", Descending: true)],
    DataListFilterGroup.Empty);

var result = schema.ExecuteInMemory(
    [new Product(1, "Keyboard", 120m), new Product(2, "Monitor", 350m), new Product(3, "Mouse", 40m)],
    request);

Console.WriteLine($"{result.TotalCount} products, most expensive first: {result.Items[0].Name}");

sealed record Product(int Id, string Name, decimal Price);
```

This prints `Klyroo.Table: Klyroo.Table.Core + Klyroo.Table` and `3 products, most expensive first: Monitor`.

Then Blazor. With `AddKlyrooStack()` registered and the stylesheets loaded, wrap your router in `<KlyApp>` and use the components:

```razor
@page "/"
@inject FormService Forms

<KlyDashboardStat Label="Active accounts" Value="128" Compare="112" />
<KlyButton Label="New account" Color="KlyColor.Primary" OnClick="OpenFormAsync" />

@code {
    private sealed class Account
    {
        public string Name { get; set; } = "";
    }

    private static readonly FormSchema<Account> NewAccount = FormSchema.For<Account>(s =>
    {
        s.FormKey = "new-account";
        s.Title = "New account";
        s.Field(a => a.Name, f => f.Label("Company name").Required());
    });

    private Task OpenFormAsync() => Forms.CreateFormAsync(NewAccount, mode: FormShellMode.Drawer);
}
```

The page needs `<KlyFormProvider />` inside `<KlyApp>` to show the drawer, as in the templates.

## Documentation

| | |
| :--- | :--- |
| [Getting started](https://github.com/klyroo/klyroo-stack/blob/main/docs/getting-started.md) | Step-by-step first integration |
| [Guides](https://github.com/klyroo/klyroo-stack/blob/main/docs/guides.md) | Task-oriented recipes |
| [Concepts](https://github.com/klyroo/klyroo-stack/blob/main/docs/concepts.md) | How the library works |
| [Platforms](https://github.com/klyroo/klyroo-stack/blob/main/docs/platforms.md) | Render modes, .NET MAUI, NativeAOT |
| [API reference](https://github.com/klyroo/klyroo-stack/blob/main/docs/api-reference.md) | Every public type and member |
| [FAQ](https://github.com/klyroo/klyroo-stack/blob/main/docs/faq.md) | Troubleshooting and limitations |

## Compatibility

- .NET 10 and .NET 11: `Klyroo.Stack` and `Klyroo.Stack.Core` target `net10.0` and `net11.0`, and `Klyroo.Stack.Mcp` targets `net10.0`. Building this repository needs the .NET 11 SDK: `global.json` pins 11.0.100 and rolls forward to a newer major.
- Blazor render modes: Klyroo.UI documents Static SSR, Interactive Server, WebAssembly and Auto. The hub site runs Interactive Server and WebAssembly.
- .NET MAUI Blazor Hybrid: `Klyroo.Stack` declares `browser`, `ios`, `android`, `maccatalyst` and `windows` as supported platforms. According to the Klyroo.UI documentation only Android has been run on an emulator so far.
- NativeAOT and trimming: `Klyroo.Stack.Core` is `IsAotCompatible` and `IsTrimmable`. `Klyroo.Stack` is `IsTrimmable` but not declared AOT compatible.
- The tools and templates need the .NET 10 runtime or newer.

## Klyroo ecosystem

Klyroo is a family of independent .NET libraries that compose. Each one has its own repository, versions and releases.

| Library | Description |
| :--- | :--- |
| [Klyroo.UI](https://github.com/klyroo/klyroo-ui) | Accessible Blazor components for the web and .NET MAUI Blazor Hybrid, styled with Tailwind CSS v4 |
| [Klyroo.Query](https://github.com/klyroo/klyroo-query) | Typed query model, URL state sync, and IQueryable / EF Core execution |
| [Klyroo.DB](https://github.com/klyroo/klyroo-db) | Client database: live LINQ queries, optimistic writes and offline storage |
| [Klyroo.Table](https://github.com/klyroo/klyroo-table) | Data lists with table and card-grid layouts, filters, selection and actions |
| [Klyroo.Form](https://github.com/klyroo/klyroo-form) | Forms bound to a C# model (or described as data), validation and wizards |
| [Klyroo.Charts](https://github.com/klyroo/klyroo-charts) | Charts composed from marks, scales and transforms, for Blazor, .NET MAUI and SVG files |
| [Klyroo.Dashboard](https://github.com/klyroo/klyroo-dashboard) | Dashboard controller, filters and Blazor blocks: stats, gauges, charts, tables and feeds |
| [Klyroo.Display](https://github.com/klyroo/klyroo-display) | Code highlighting, secret and file list components, media player controls and file preview |
| [Klyroo.Spreadsheet](https://github.com/klyroo/klyroo-spreadsheet) | Import wizard for CSV, TSV, Excel and pasted data, with column and value mapping |
| [Klyroo.Guides](https://github.com/klyroo/klyroo-guides) | Product tours and getting started checklists, written in C# |
| [Klyroo.Agent](https://github.com/klyroo/klyroo-agent) | Bridge that lets AI agents read and act on Klyroo forms, dashboards and imports |
| [Klyroo.Hotkey](https://github.com/klyroo/klyroo-hotkey) | Server-side .NET client for Hotkey cloud browsers, human handoffs and signed webhooks |
| **[Klyroo.Stack](https://github.com/klyroo/klyroo-stack)** | Meta-package, MCP documentation server and `dotnet new` templates |

## Contributing

Klyroo is built in the open, and a contribution of any size helps, in this repository or in any library of the family, from a typo in a guide to a new template page. A few places to start:

- **Pick a good first issue.** [This search](https://github.com/search?q=org%3AKlyroo+label%3A%22good+first+issue%22+state%3Aopen&type=issues) lists the open ones in every Klyroo repository, and the [hub's own](https://github.com/Klyroo/klyroo-stack/issues?q=is%3Aopen+label%3A%22good+first+issue%22) are about the templates, the playground, the MCP server and the documentation sites. Each one names the files to touch and how to check the result.
- **Run a template on a platform nobody has tried.** `klyroo-maui` declares Android, iOS, Mac Catalyst and Windows; the generated app has run on an Android emulator only, never on a device, and the other targets have not been built. Generating it on another platform and reporting what happens, working or not, is useful on its own.
- **Improve the documentation.** Every page of [klyroo.xyz](https://klyroo.xyz/) and of each library site has an "Edit this page" link to its Markdown file in `docs/`.
- **Join the community on [Discord](https://klyroo.xyz/discord/).** Ask for help, show what you build with Klyroo, and talk with the people who write it.
- **Ask or answer in [Discussions](https://github.com/Klyroo/klyroo-stack/discussions).** A question shows us where the docs fall short, and an answer you already know saves someone an afternoon.

[CONTRIBUTING.md](https://github.com/klyroo/klyroo-stack/blob/main/CONTRIBUTING.md) walks you from a fresh clone to an open pull request, with a map of the family and of this repository. Please follow the [code of conduct](https://github.com/klyroo/klyroo-stack/blob/main/CODE_OF_CONDUCT.md), and report security issues privately as described in [SECURITY.md](https://github.com/klyroo/klyroo-stack/blob/main/SECURITY.md).

The [contributor graph](https://github.com/Klyroo/klyroo-stack/graphs/contributors) lists everyone who has helped build Klyroo.Stack.

[![Contributors to Klyroo.Stack](https://contrib.rocks/image?repo=Klyroo/klyroo-stack)](https://github.com/Klyroo/klyroo-stack/graphs/contributors)

## License

[MIT](https://github.com/klyroo/klyroo-stack/blob/main/LICENSE)
