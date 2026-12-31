# Versioning and migration

What a Klyroo version number promises, how an API is removed, and what to change when you move from one version to the next.

- [The version number](#the-version-number)
- [What the promise covers](#what-the-promise-covers)
- [How an API is removed](#how-an-api-is-removed)
- [Preview libraries](#preview-libraries)
- [Supported .NET versions](#supported-net-versions)
- [How the promise is checked](#how-the-promise-is-checked)
- [Migrate from 0.1.0-preview](#migrate-from-010-preview)

## Migrating to the 0.2 preview

- **UI** — `Color` and `Size` are nullable inputs. A null value inherits the component or application default at render time. Replace `IToastService` with `IKlyToastService`, `ISlotOverrides` with `IKlySlotOverrides`, and `ButtonVariant` with `KlyButtonVariant`. Extensions implement `IKlyThemeExtension.AllThemes` so the class extractor can discover their themes without reflection. Shared tokens ship as a transitive dependency.
- **Selection** — Use `KlySelectMenu<TValue>` for one value and `KlyMultiSelectMenu<TValue>` for multiple values. Specify the value type on remote providers, results and `KlyRemoteOptions<TValue>`.
- **Query and Table** — Replace `new FilterValue.Range(new FilterValue.Number(1), null)` with `new FilterValue.NumberRange(1, null)`. Use `DateRange` or `MomentRange` for temporal bounds. Move field formatting, comparisons and numeric reads to `schema.Rows`. Cursor paging skips the total count unless you pass `includeCount: true` to `ToRequest`.
- **Charts and Dashboard** — Add `Klyroo.Charts`, register `AddKlyrooCharts()` and import `Klyroo.Charts` where you used the UI chart. Dashboard registers Charts automatically. The Blazor chart now uses `kly-plot`. Use the selection callback for source rows because a focus group can omit missing values.
- **Form** — Static forms omit one-time code values from rendered inputs. Custom submit buttons that construct field actions must percent-encode each key separately before joining the parts with a pipe.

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

Update the version of every Klyroo package and build. No public API that was in a package on NuGet has been removed or changed since `0.1.0-preview.1`, in any of the libraries: the package comparison described above finds no break between that release and this one.

The changelogs have lines marked **Breaking** under `0.1.0-preview.3`. They describe changes made before the first package was published, so they concern you only if you built a library from source before then.

One API is obsolete. In a WebAssembly client, replace `ApplyCultureCookieAsync` with `ApplyServerCultureAsync`, which also follows a culture that the server chose without a cookie:

```csharp
await host.Services.ApplyServerCultureAsync();
```

What behaves differently, with the same API, is in the **Changed** and **Fixed** sections of each changelog: [UI](https://github.com/Klyroo/klyroo-ui/blob/main/CHANGELOG.md), [Query](https://github.com/Klyroo/klyroo-query/blob/main/CHANGELOG.md), [Table](https://github.com/Klyroo/klyroo-table/blob/main/CHANGELOG.md), [Form](https://github.com/Klyroo/klyroo-form/blob/main/CHANGELOG.md), [Charts](https://github.com/Klyroo/klyroo-charts/blob/main/CHANGELOG.md), [Dashboard](https://github.com/Klyroo/klyroo-dashboard/blob/main/CHANGELOG.md), [Display](https://github.com/Klyroo/klyroo-display/blob/main/CHANGELOG.md), [Spreadsheet](https://github.com/Klyroo/klyroo-spreadsheet/blob/main/CHANGELOG.md), [Guides](https://github.com/Klyroo/klyroo-guides/blob/main/CHANGELOG.md), [Agent](https://github.com/Klyroo/klyroo-agent/blob/main/CHANGELOG.md), [Hotkey](https://github.com/Klyroo/klyroo-hotkey/blob/main/CHANGELOG.md) and [DB](https://github.com/Klyroo/klyroo-db/blob/main/CHANGELOG.md).

Each later version that breaks an API gets a section here, with the code before and after.
