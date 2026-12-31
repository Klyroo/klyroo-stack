# Klyroo.Stack API reference

> Generated from the compiled assemblies and their XML documentation. Do not edit by hand.

## Klyroo.Stack.Core

Static classes and extensions (1) · Records (1)

### Static classes and extensions

#### `KlyrooStackCatalog`

`Klyroo.Stack` · service

The registry of the twelve libraries of the Klyroo ecosystem. It maps a component or controller name to the library, packages, `dotnet new` short name and agent skill that own it.

| Property | Type | Description |
| :--- | :--- | :--- |
| `static Modules` | `IReadOnlyList<KlyrooStackModule>` | One entry for each of the twelve libraries of the Klyroo ecosystem. |

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static GetModule(string idOrName)` | `KlyrooStackModule?` | Finds a module by its repository ID (e.g. `"klyroo-table"`) or package name (e.g. `"Klyroo.Table"`, a MAUI package such as `"Klyroo.Table.Maui"`, or an add-on such as `"Klyroo.Form.DataAnnotations"`). |
| `static ResolveComponentModule(string componentOrControllerName)` | `KlyrooStackModule?` | Finds the owning `KlyrooStackModule` for a given component or controller name (case-insensitive). |

### Records

#### `KlyrooStackModule`

`Klyroo.Stack` · record

Describes one repository/module in the Klyroo ecosystem. `KlyrooStackModule.RepositoryPath`, `KlyrooStackModule.SolutionFile` and `KlyrooStackModule.SkillPath` are relative to the folder that holds the sibling Klyroo clones (for example `klyroo-ui/Klyroo.UI.slnx`).

| Constructor | Description |
| :--- | :--- |
| `KlyrooStackModule(string Id, string Name, string RepositoryPath, string SolutionFile, string? CorePackage, string UiPackage, string TemplateShortName, string SkillPath, string Summary, IReadOnlyList<string> KeyComponents, IReadOnlyList<string>? AddOnPackages = null, string AccentHex = "#ffd23f", string LandingPagePath = "", bool InMetaPackage = true, string? MauiPackage = null)` | Describes one repository/module in the Klyroo ecosystem. `KlyrooStackModule.RepositoryPath`, `KlyrooStackModule.SolutionFile` and `KlyrooStackModule.SkillPath` are relative to the folder that holds the sibling Klyroo clones (for example `klyroo-ui/Klyroo.UI.slnx`). |

| Property | Type | Description |
| :--- | :--- | :--- |
| `AccentHex` (init) | `string` | The accent color of the library, as a hex string. |
| `AddOnPackages` (init) | `IReadOnlyList<string>?` | Optional packages of the library that `Klyroo.Stack` does not include (for example `Klyroo.UI.Server`); add them to an app that needs them. |
| `CorePackage` (init) | `string?` | The headless package of the library, or null when it has none. |
| `Id` (init) | `string` | The repository name, such as `klyroo-table`. |
| `InMetaPackage` (init) | `bool` | Whether the library is included in the `Klyroo.Stack` meta-package and registered by `AddKlyrooStack()`. |
| `KeyComponents` (init) | `IReadOnlyList<string>` | The main public types and components of the library, used by `KlyrooStackCatalog.ResolveComponentModule`. |
| `LandingPagePath` (init) | `string` | The path of the library page on the documentation site, such as `/table`. |
| `MauiPackage` (init) | `string?` | The native .NET MAUI package of the library (for example `Klyroo.UI.Maui`), or null when it has none. |
| `Name` (init) | `string` | The library name, such as `Klyroo.Table`. |
| `RepositoryPath` (init) | `string` | The repository folder, relative to the folder that holds the sibling clones. |
| `SkillPath` (init) | `string` | The agent skill file of the repository, relative to the folder that holds the sibling clones. |
| `SolutionFile` (init) | `string` | The solution file of the repository, relative to the same folder. |
| `Summary` (init) | `string` | A one-sentence description of what the library offers. |
| `TemplateShortName` (init) | `string` | The short name of the `Klyroo.Templates` project template (`dotnet new`) that best shows the library: `klyroo-saas`, `klyroo-admin`, `klyroo-headless` or `klyroo-maui`. |
| `UiPackage` (init) | `string` | The Blazor package of the library. |

## Klyroo.Stack

Static classes and extensions (1)

### Static classes and extensions

#### `KlyrooStackServiceCollectionExtensions`

`Klyroo.Stack` · service

Dependency injection extensions of the `Klyroo.Stack` meta-package.

| Method | Returns | Description |
| :--- | :--- | :--- |
| `static AddKlyrooStack(IServiceCollection services, Action<KlyrooOptions>? configureUi = null, Action<KlyrooTableOptions>? configureTable = null)` | `IServiceCollection` | Registers the entire Klyroo ecosystem in one call: `Klyroo.UI`, `Klyroo.Query`, `Klyroo.Table`, `Klyroo.Form`, `Klyroo.Charts`, `Klyroo.Dashboard`, `Klyroo.Display`, `Klyroo.Spreadsheet`, `Klyroo.Guides`, and `Klyroo.Agent`. Works in Blazor Web App (SSR / Interactive Server / WebAssembly) and .NET MAUI Blazor Hybrid. In an app with a WebAssembly client, call it in the server and in the client `Program.cs` with the same configuration. The package also has `Klyroo.DB`, whose database is a class of your app: register it with `AddKlyrooDB<AppDb>()`. |
