# Versioning and migration

What a Klyroo version number promises, how an API is removed, and what to change when you move from one version to the next.

- [The version number](#the-version-number)
- [What the promise covers](#what-the-promise-covers)
- [How an API is removed](#how-an-api-is-removed)
- [Preview libraries](#preview-libraries)
- [Supported .NET versions](#supported-net-versions)
- [How the promise is checked](#how-the-promise-is-checked)
- [Migrate from 0.1.0-preview](#migrate-from-010-preview)
- [Migrate to 0.2.0-preview](#migrate-to-020-preview)

## The version number

Klyroo follows [Semantic Versioning](https://semver.org/). From `1.0.0`:

| Part | Changes when | What you do to upgrade |
| :--- | :--- | :--- |
| Major (`2.0.0`) | A public API is removed or changes in a way that can break your code. | Read the migration notes. |
| Minor (`1.1.0`) | A feature is added, or an API is marked obsolete. | Nothing. Fix the obsolete warnings when it suits you. |
| Patch (`1.0.1`) | A bug is fixed. | Nothing. |

Before `1.0.0` the version is `0.x`, and a minor version or a new preview may break an API. Each break is listed in the changelog of the library, on a line that starts with **Breaking**.

Every Klyroo package is released with the same version, and a package depends on the others in exactly that version. Upgrade all the Klyroo packages of an app together. A library can therefore have a new version with no change of its own: its changelog says so.

## What the promise covers

The public API is every public and protected type and member that the API reference of a library lists: [UI](https://github.com/Klyroo/klyroo-ui/blob/main/docs/api-reference.md), [Query](https://github.com/Klyroo/klyroo-query/blob/main/docs/api-reference.md), [Table](https://github.com/Klyroo/klyroo-table/blob/main/docs/api-reference.md) and [Form](https://github.com/Klyroo/klyroo-form/blob/main/docs/api-reference.md). The promise also covers the `--klyroo-*` CSS variables and the MSBuild properties that the documentation describes.

It does not cover:

- **Public types that are plumbing.** Razor needs some types to be public although an app never names them. They carry `[EditorBrowsable(EditorBrowsableState.Never)]` or live in a namespace that ends with `Internal`, and the API reference leaves them out.
- **The markup a component renders.** Element nesting, `data-*` attributes and Tailwind classes can change in a minor version to fix a bug or an accessibility problem. Style a component with its parameters, its slots and the theme, and find it in your tests by role and label.
- **The words of messages.** Translations, exception messages and log texts can be corrected at any time.
- **New members.** A minor version can add a parameter to a component, a value to an enum, or a member with a default implementation to an interface. Give a `switch` over a Klyroo enum a default arm.

## How an API is removed

1. A minor version adds the replacement and marks the old API with `[Obsolete]`. The message names the replacement, and the changelog has a line under **Deprecated**. The old API keeps working.
2. The old API stays for at least one minor version after the one that marked it.
3. The next major version can remove it, with a migration note on this page.

For example, an API marked obsolete in `1.2.0` still works in `1.3.0`, and can be gone from `2.0.0` at the earliest.

One exception: a security problem that cannot be fixed without breaking an API is fixed at once, and the security advisory says what breaks.

## Preview libraries

Klyroo.UI, Klyroo.Query, Klyroo.Table and Klyroo.Form reach `1.0.0` first. Klyroo.DB, Klyroo.Charts, Klyroo.Dashboard, Klyroo.Display, Klyroo.Spreadsheet, Klyroo.Guides, Klyroo.Agent, Klyroo.Hotkey and Klyroo.Stack stay in preview after that: they work with each release of the four, but their own API can still change between two previews. The [roadmap](https://github.com/Klyroo/klyroo-stack/issues/26) has the dates, and says when a preview library is promoted.

## Supported .NET versions

The packages target .NET 10 and .NET 11. Dropping a .NET version that Microsoft still supports is a breaking change, so it needs a major version; dropping one that is out of support does not. [Platforms](platforms.md) lists the render modes and the MAUI targets, with what has been verified.

## How the promise is checked

- Packing Klyroo.UI, Klyroo.Query, Klyroo.Table or Klyroo.Form compares its public API with the last release on NuGet, and fails when a member is gone or changed. CI packs on every pull request.
- The tests of klyroo-stack check that the API reference of every library is up to date, and that each public type is explained in a guide or a component page.

## Migrate from 0.1.0-preview

From one `0.1.0` preview to a later one, update the version of every Klyroo package and build. No public API that was in a package on NuGet was removed or changed between `0.1.0-preview.1` and `0.1.0-preview.4`, in any of the libraries.

The changelogs have lines marked **Breaking** under `0.1.0-preview.3`. They describe changes made before the first package was published, so they concern you only if you built a library from source before then.

One API is obsolete. In a WebAssembly client, replace `ApplyCultureCookieAsync` with `ApplyServerCultureAsync`, which also follows a culture that the server chose without a cookie:

```csharp
await host.Services.ApplyServerCultureAsync();
```

What behaves differently, with the same API, is in the **Changed** and **Fixed** sections of each changelog: [UI](https://github.com/Klyroo/klyroo-ui/blob/main/CHANGELOG.md), [Query](https://github.com/Klyroo/klyroo-query/blob/main/CHANGELOG.md), [Table](https://github.com/Klyroo/klyroo-table/blob/main/CHANGELOG.md), [Form](https://github.com/Klyroo/klyroo-form/blob/main/CHANGELOG.md), [Charts](https://github.com/Klyroo/klyroo-charts/blob/main/CHANGELOG.md), [Dashboard](https://github.com/Klyroo/klyroo-dashboard/blob/main/CHANGELOG.md), [Display](https://github.com/Klyroo/klyroo-display/blob/main/CHANGELOG.md), [Spreadsheet](https://github.com/Klyroo/klyroo-spreadsheet/blob/main/CHANGELOG.md), [Guides](https://github.com/Klyroo/klyroo-guides/blob/main/CHANGELOG.md), [Agent](https://github.com/Klyroo/klyroo-agent/blob/main/CHANGELOG.md), [Hotkey](https://github.com/Klyroo/klyroo-hotkey/blob/main/CHANGELOG.md) and [DB](https://github.com/Klyroo/klyroo-db/blob/main/CHANGELOG.md).

## Migrate to 0.2.0-preview

This version reshapes the public API before `1.0.0`, so an app that uses UI, Query, Table, Form or the UI chart has code to change. Update every Klyroo package together, build, and follow the errors with the sections below. The changelog of each library has the full list.

### Klyroo.UI

Types that had a common name start with `Kly`. The members do not change.

| Before | After |
| :--- | :--- |
| `IToastService` | `IKlyToastService` |
| `ButtonVariant`, `CardVariant`, `FieldVariant`, `TabsVariant` and the other `...Variant` enums | `KlyButtonVariant`, `KlyCardVariant`, `KlyFieldVariant`, `KlyTabsVariant` |
| `InputType`, `ButtonType`, `PinInputType` | `KlyInputType`, `KlyButtonType`, `KlyPinInputType` |
| `DrawerDirection`, `SlideoverSide`, `ChatRole`, `ChatStatus`, `ChatSide` | `KlyDrawerDirection`, `KlySlideoverSide`, `KlyChatRole`, `KlyChatStatus`, `KlyChatSide` |
| `ISlotOverrides` | `IKlySlotOverrides` |

`Color` and `Size` are nullable, and null means "the default of the application or of the component". A component of yours that passes them on declares `KlyColor?` and `KlySize?`.

A select menu holds one value, and a menu with several values is a component of its own:

```razor
@* Before *@
<KlySelectMenu Items="Languages" Multiple @bind-Value="_languages" />

@* After *@
<KlyMultiSelectMenu Items="Languages" @bind-Value="_languages" />
```

A `KlySelectMenu` without `Multiple` was bound to a list of one value. Bind it to the value itself. The types of remote options say the type of the value: `KlyOptionsProvider<TValue>`, `KlyOptionsResult<TValue>`, `KlySelectedOptionsResolver<TValue>` and `KlyRemoteOptions<TValue>`.

A theme extension implements `IKlyThemeExtension`, whose `AllThemes` returns its themes, so the class extractor finds them without reflection.

In a native MAUI app, the types that the web components also have (`KlyColor`, `KlySize`, `KlyVariant` and the other enums) moved from the namespace `Klyroo.UI.Maui` to `Klyroo.UI`, and the theme class `KlyTheme` is now `KlyMauiTheme`:

```csharp
using Klyroo.UI;
using Klyroo.UI.Maui;
```

A script of yours that uses the agent runtime or the headless helpers of the Klyroo.UI script (`Klyroo.agent`, `Klyroo.behaviors`, `Klyroo.definePrimitive`) loads them first:

```js
await Klyroo.loadAgent();
```

### Charts

The chart moved from Klyroo.UI to Klyroo.Charts. Its parameters do not change.

```bash
dotnet add package Klyroo.Charts --prerelease
```

```csharp
builder.Services.AddKlyrooCharts();
```

Add `@using Klyroo.Charts` to `_Imports.razor`. `AddKlyrooDashboard()` and `AddKlyrooStack()` register the charts by themselves. The element in the page is `kly-plot`, which matters to a browser test that looks for the chart.

### Klyroo.Query

A range filter has a type for its values:

```csharp
// Before
var total = new FilterValue.Range(new FilterValue.Number(100), null);

// After
var total = new FilterValue.NumberRange(100, null);
```

`DateRange` takes `DateOnly?` bounds and `MomentRange` takes `DateTimeOffset?` bounds. Reading a field of a row moved from the schema to `schema.Rows`:

```csharp
// Before
var text = schema.FormatField(order, "total");

// After
var text = schema.Rows.FormatField(order, "total");
```

A list that pages by cursor no longer counts every row. Pass `includeCount: true` to `ToRequest` to get the total.

### Klyroo.Table

The slots of `DataListUi` are grouped by the area of the list. The [component pages](https://github.com/Klyroo/klyroo-table/blob/main/docs/components/data-list.md) list them with their group. The slot names of a theme do not change.

```razor
@* Before *@
<KlyDataList Items="_orders" Schema="_schema" Ui="@(new() { ResultCount = "font-medium", Td = "py-1" })" />

@* After *@
<KlyDataList Items="_orders" Schema="_schema" Ui="@(new() { Toolbar = new() { ResultCount = "font-medium" }, Table = new() { Cell = "py-1" } })" />
```

- `DataListSelectionScope.All` is `DataListSelectionScope.AcrossPages`.
- The `Filtered` summary of a list over a provider or a queryable is empty until your source gives the totals, in `DataListResult<T>.Summaries` or with `DataListSummaries<T>.ResolveAsync`. It showed the total of the loaded page before.
- `KlyDataListColumn.Property` and `DataListTree<T>.Children` can be null: a column can take a `Value` function, and a tree can load its children with `LoadChildrenAsync`. Code that reads them checks for null.

### Klyroo.Form

The conditions and rules of a column of a repeatable list receive the row:

```csharp
// Before
row.Field(l => l.Qty, f => f.VisibleWhen(form => form.Get(express)).Rule((value, form) => value > 0, "Enter a quantity"));

// After
row.Field(l => l.Qty, f => f.VisibleWhen((line, form) => form.Get(express)).Rule((value, line, form) => value > 0, "Enter a quantity"));
```

`RuleAsync` takes `(value, line, form, ct)`. A method of yours that configures a column takes a `FormCellBuilder<TModel, TItem, TValue>`.

- An extension method on `FormFieldBuilder<TModel, TValue>` still works on a field. Write it on `FormFieldBuilderBase<TModel, TValue, TBuilder>` to use it on a column too.
- A call that names the type arguments of a setting drops them: `f.Range<Numbers, short>(-5, 5)` becomes `f.Range((short)-5, (short)5)`.
- `SubmitAsync`, `NextStepAsync` and `PreviousStepAsync` take an optional `CancellationToken`. A method group passed as a `Func<Task<bool>>` becomes a lambda: `() => form.SubmitAsync()`.
- `DataAnnotationsOptions.Services` is gone. The components give the services of the user to the attributes. Without a component, set `FormController<TModel>.Services`.
- A class of yours that implements `IFormRuntime` or `IFormFieldAccess` implements every member.
- A statically rendered form no longer writes a one-time code back in the page. A submit button of yours that builds a field action percent-encodes each key before it joins them with a pipe.

Each later version that breaks an API gets a section here, with the code before and after.
