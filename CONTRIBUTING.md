# Contributing to klyroo-stack

Thanks for helping build Klyroo. This guide takes you from a fresh clone to a merged pull request: what kind of help is most useful, how to get a working build, where the code lives, and what a reviewer looks for. Klyroo is a family of independent repositories, each with its own issues, tests, versions and releases, so a change usually belongs to exactly one of them. This one is **Klyroo.Stack**, the hub: the meta-packages, the MCP documentation server, the `dotnet new` templates, the documentation sites of every library, the playground and the benchmarks.

## Ways to contribute

You do not need to write C# to make a difference, a contribution to any repository of the family counts the same, and none of these needs permission first:

| Contribution | Where to start | Good to know |
| :--- | :--- | :--- |
| Fix a small, well-scoped problem | [Good first issues across the family](https://github.com/search?q=org%3AKlyroo+label%3A%22good+first+issue%22+state%3Aopen&type=issues), or [the ones of this repository](https://github.com/Klyroo/klyroo-stack/issues?q=is%3Aopen+label%3A%22good+first+issue%22) | Each one names the files involved and how to check the result. Comment on it to say you are taking it. |
| Change a component or an engine | The repository of that library: [klyroo-ui](https://github.com/klyroo/klyroo-ui), [klyroo-query](https://github.com/klyroo/klyroo-query), [klyroo-db](https://github.com/klyroo/klyroo-db), [klyroo-table](https://github.com/klyroo/klyroo-table), [klyroo-form](https://github.com/klyroo/klyroo-form), [klyroo-charts](https://github.com/klyroo/klyroo-charts), [klyroo-dashboard](https://github.com/klyroo/klyroo-dashboard), [klyroo-display](https://github.com/klyroo/klyroo-display), [klyroo-spreadsheet](https://github.com/klyroo/klyroo-spreadsheet), [klyroo-guides](https://github.com/klyroo/klyroo-guides), [klyroo-agent](https://github.com/klyroo/klyroo-agent), [klyroo-hotkey](https://github.com/klyroo/klyroo-hotkey) | The hub only references the libraries. A bug in `KlyDataList` is fixed in klyroo-table, and each library has its own contributing guide. |
| Improve the docs | `README.md` and `docs/` of any repository | Every page of [klyroo.xyz](https://klyroo.xyz/) and of each `<short>.klyroo.xyz` site links to its source with "Edit this page". A clearer sentence, a missing step or a fixed example all count. |
| Try a template on a platform | `templates/Klyroo.Templates/content/klyroo-maui` | The template declares Android, iOS, Mac Catalyst and Windows; the generated app has run on an Android emulator only, never on a device, and the other targets have not been built. A report of what happens on another platform is useful even without a fix. |
| Improve a playground page | `playground/Klyroo.Playground/Pages` | One page per library. A real parameter of the library that has no knob yet, or generated code that differs from what the page renders, is a good issue to open, then fix. |
| Add a test | `tests/` | A test that pins down a behavior the docs promise (an MCP tool answer, a catalog entry, a link the docs site resolves) but no test checks is always welcome. |
| Help someone else | [Discord](https://klyroo.xyz/discord/), [Discussions](https://github.com/Klyroo/klyroo-stack/discussions) and open issues | Reproducing a reported bug, or answering a question you know the answer to, saves a maintainer time. |

For anything larger than a bug fix (a new template, a new MCP tool, a change of behavior), open an issue or a discussion first so the design is agreed before you write code. That conversation avoids a pull request that cannot be merged as written.

## Your first pull request

1. **Clone the repository next to its siblings.** The meta-packages, the sites, the playground and the tests reference every library by relative path (`../klyroo-ui`, `../klyroo-hotkey`, ...), and CI checks out every sibling the same way (on the branch of the same name as yours when it exists there, otherwise on `main`), so the hub needs the whole family in one folder:

   ```bash
   mkdir klyroo && cd klyroo
   for r in ui hotkey query db table form charts dashboard display spreadsheet guides agent stack; do
     git clone https://github.com/klyroo/klyroo-$r.git
   done
   cd klyroo-stack
   ```

   Fork `klyroo-stack` on GitHub first if you do not have write access, and clone your fork in its place.

2. **Install the .NET 11 SDK.** `global.json` pins 11.0.100 and rolls forward to a newer major. Install it from [dot.net](https://dot.net). Node.js 22 is only needed to regenerate the stylesheet of the hub site (`npm run site:css`, which uses the Tailwind CLI installed in `../klyroo-ui`) and for the accessibility audit.

3. **Build and run the quick tests** to confirm your setup before you change anything. The filter leaves out the browser tests, as the CI quick run does (see [Browser tests](#browser-tests)):

   ```bash
   dotnet build Klyroo.Stack.slnx -c Release
   dotnet test Klyroo.Stack.slnx -c Release --no-build -- --filter-not-namespace Klyroo.Stack.E2E
   ```

4. **Branch, change, test.** Name the branch after the change (`fix/mcp-search-limit`, `docs/template-options`), make the change with a test, and run the tests again.

5. **Format and open the pull request.** Run `dotnet format` on the files you touched (see below), push, and open a pull request against `main`. The template lists what the reviewer will check.

## How the code is organised

The hub sits on top of the family. An arrow points from a project to a project it references; the diagram leaves out the tests, the MSBuild tasks of Klyroo.UI and the add-on packages (`Klyroo.Query.EntityFrameworkCore`, `Klyroo.Form.DataAnnotations`, `Klyroo.UI.Server`, `Klyroo.UI.Images`, `Klyroo.Agent.AI`, `Klyroo.Agent.Chat`), the NuGet dependencies, and the internal projects of the MCP server (`Klyroo.Stack.Mcp.Model` and the `build/Klyroo.Stack.DocsBundle` generator):

```mermaid
flowchart TB
    subgraph hub["klyroo-stack (this repository)"]
        Stack["Klyroo.Stack<br/>AddKlyrooStack(), klyroo-stack.css"]
        StackCore["Klyroo.Stack.Core<br/>KlyrooStackCatalog"]
        Mcp["Klyroo.Stack.Mcp<br/>dotnet tool"] --> McpCore["Klyroo.Stack.Mcp.Core<br/>tools, prompts, resources"]
        Playground["Klyroo.Playground"]
        Site["Klyroo.Stack.Site.Client"]
        DocsSite["Klyroo.Docs.Site"]
    end
    subgraph blazor["Blazor packages, one repository each"]
        Query["Klyroo.Query"]
        DB["Klyroo.DB"]
        Table["Klyroo.Table"]
        Form["Klyroo.Form"]
        Charts["Klyroo.Charts"]
        Dashboard["Klyroo.Dashboard"]
        Display["Klyroo.Display"]
        Spreadsheet["Klyroo.Spreadsheet"]
        Guides["Klyroo.Guides"]
        Agent["Klyroo.Agent"]
    end
    subgraph engines["Headless engines: no Razor, no ASP.NET Core"]
        QueryCore["Klyroo.Query.Core"]
        DBCore["Klyroo.DB.Core"]
        TableCore["Klyroo.Table.Core"]
        FormCore["Klyroo.Form.Core"]
        ChartsCore["Klyroo.Charts.Core"]
        DashboardCore["Klyroo.Dashboard.Core"]
        DisplayCore["Klyroo.Display.Core"]
        SpreadsheetCore["Klyroo.Spreadsheet.Core"]
        GuidesCore["Klyroo.Guides.Core"]
        AgentCore["Klyroo.Agent.Core"]
    end
    UI["Klyroo.UI<br/>(klyroo-ui)"]
    UIMaui["Klyroo.UI.Maui<br/>(klyroo-ui)"]
    Maui["Klyroo.Table.Maui, Form.Maui, Charts.Maui, Dashboard.Maui,<br/>Display.Maui, Spreadsheet.Maui, Guides.Maui"]
    Hotkey["Klyroo.Hotkey<br/>(klyroo-hotkey)"]

    Stack --> StackCore
    Stack --> UI
    Stack --> blazor
    StackCore --> engines
    McpCore --> StackCore
    Playground --> Stack
    Playground --> Hotkey
    Site --> Stack
    Site --> Hotkey
    DocsSite --> Site
    DocsSite --> UI
    DocsSite --> Display
    Query --> QueryCore
    DB --> DBCore
    Table --> TableCore & QueryCore & Query & UI
    TableCore --> QueryCore
    Form --> FormCore & UI
    Charts --> ChartsCore & UI
    Dashboard --> DashboardCore & Charts & UI
    Display --> DisplayCore & UI
    Spreadsheet --> SpreadsheetCore & UI
    Guides --> GuidesCore & UI
    Agent --> AgentCore & FormCore & DashboardCore & SpreadsheetCore
    Maui -->|"the .Core of its library"| engines
    Maui --> UIMaui
```

`Klyroo.Stack.Core` and every `.Core` engine are checked by the NativeAOT and trimming analyzers, so code there must not use reflection that the trimmer cannot see. `Klyroo.Stack` adds the Blazor packages and Klyroo.UI on top. Klyroo.Hotkey is not bundled by either meta-package: only the playground and the hub site reference it. [Concepts](docs/concepts.md) explains the two layers of each library and what `AddKlyrooStack()` registers.

| Path | What lives there |
| :--- | :--- |
| `src/Klyroo.Stack` | `KlyrooStackServiceCollectionExtensions` (`AddKlyrooStack()`) and `wwwroot/klyroo-stack.css`, the precompiled stylesheet (see [Rebuild klyroo-stack.css](#rebuild-klyroo-stackcss)). |
| `src/Klyroo.Stack.Core/KlyrooStackCatalog.cs` | The catalog of the family: one `KlyrooStackModule` per library with its packages, template, agent skill and key components. |
| `src/Klyroo.Stack.Mcp`, `src/Klyroo.Stack.Mcp.Core`, `src/Klyroo.Stack.Mcp.Model` | The `klyroo-stack-mcp` tool, its tools, prompts and resources (`DocsTools`, `DocsPrompts`, `DocsResources`), and the model of the documentation bundle it reads. |
| `build/Klyroo.Stack.ApiReference` | Writes `docs/api-reference.md` of every repository of the family from the compiled assemblies and their XML documentation (see [API reference](#api-reference)). |
| `build/Klyroo.Stack.DocsBundle` | Writes the documentation bundle of the MCP server from Klyroo.UI and the `docs/` of every library, and the component pages of the Klyroo.UI docs. |
| `templates/Klyroo.Templates/content` | One folder per template: `klyroo-saas`, `klyroo-admin`, `klyroo-headless`, `klyroo-maui`. The template pack is not in `Klyroo.Stack.slnx`. |
| `docs-site/Klyroo.Docs.Site` | The site that renders the README and `docs/` of every library (see [Documentation sites](#documentation-sites)): `Library` reads a repository, `Content` renders Markdown, `Export` writes the static site, `Components/Showcase` is the home page of klyroo.xyz. |
| `playground/Klyroo.Playground` | The playground (see [The playground](#the-playground)): `Pages` has one page per library, `Shared/Pg*.razor` the knobs, `Shell/Knobs.cs` keeps them in the address. |
| `demo/Klyroo.Demo` | The live demo of the `klyroo-admin` template at [klyroo.xyz/demo](https://klyroo.xyz/demo/): a standalone WebAssembly app that compiles the files of `templates/Klyroo.Templates/content/klyroo-admin/Ui`. Change the pages there, and only the bar at the top here. |
| `site/` | The hub site, a Blazor Web App that runs locally (`Klyroo.Stack.Site`, `.Client` with the examples, and `DemoWatchdog`, a startup hook for the template demos it hosts). The browser tests drive it. |
| `benchmarks/Klyroo.Stack.Benchmarks` | The BenchmarkDotNet benchmarks that [docs/benchmarks.md](docs/benchmarks.md) reports, and how to run them. |
| `build/` | The scripts: `pack-feed.sh`, `verify-templates.sh`, `publish-playground.sh`, `publish-demo.sh`, `build-stack-css.sh`, `tag-release.sh`, `verify-a11y.mjs`, and `Version.props`; and the programs they run, such as `Klyroo.Playground.Prerender`. |
| `skills/klyroo-stack/SKILL.md` | The agent skill that routes a coding agent to the skill of each library. |
| `tests/` | `Klyroo.Stack.Tests` (meta-packages, catalog, template content), `Klyroo.Stack.Mcp.Tests`, `Klyroo.Docs.Site.Tests`, `Klyroo.Stack.Site.Tests` and the browser tests in `Klyroo.Stack.E2E`. |
| `docs/` | The pages of [klyroo.xyz](https://klyroo.xyz/). `docs/api-reference.md` is generated (see [API reference](#api-reference)): do not edit it by hand. |

## Build, test, format

```bash
dotnet build Klyroo.Stack.slnx -c Release
dotnet test Klyroo.Stack.slnx -c Release --no-build -- --filter-not-namespace Klyroo.Stack.E2E
dotnet format Klyroo.Stack.slnx --include src/ tests/ site/ build/ benchmarks/   # fix formatting of the files you touched
```

CI runs the same `dotnet format` with `--verify-no-changes` on those five folders and reports the differences, but does not fail on them yet.

The build treats warnings as errors and nullable reference types are enabled everywhere: fix a warning instead of suppressing it, and justify any `#pragma` or `[SuppressMessage]` in the code.

### API reference

`docs/api-reference.md` of every repository of the family, this one included, is generated from the Release `net11.0` assemblies of its packable projects and their XML documentation. After a change to a public type, member or doc comment, build, then regenerate from klyroo-stack:

```bash
dotnet build Klyroo.Stack.slnx -c Release          # builds the assemblies of every repository
dotnet run --project build/Klyroo.Stack.ApiReference -c Release                       # every repository
dotnet run --project build/Klyroo.Stack.ApiReference -c Release -- --repo klyroo-table # one repository
dotnet run --project build/Klyroo.Stack.ApiReference -c Release -- --check             # exit code 1 if a page is stale
```

`--out <dir>` writes the pages to `<dir>/<repo>/docs/api-reference.md` instead of the repositories, `--root <dir>` reads the repositories from another folder. `ApiReferenceTests` in `Klyroo.Stack.Tests` fails when a page differs from what the generator writes, and when a packable project of a repository is missing from `build/Klyroo.Stack.ApiReference/ApiReferenceRepository.cs` (the native `.Maui` packages are left out: they build only with the MAUI workload).

### Browser tests

`tests/Klyroo.Stack.E2E` drives the hub site (`site/Klyroo.Stack.Site`) and what it serves in a real browser with Playwright for .NET: the component pages of Klyroo.UI and of the sister libraries in the four render modes (an axe theory per family plus behavior tests), the guides, the `/templates` gallery, and the live demos of the templates behind the reverse proxy of the docs host. The templates themselves live in `klyroo-ui`, whose `tests/Klyroo.UI.E2E` runs each one on its own; the checks of a template are compiled from there (`klyroo-ui/tests/Klyroo.UI.E2E/Checks`), so one scenario runs against the template alone and against its demo. Two classes cover the project templates of this repository: `SaasAppTests` and `AdminAppTests` generate `klyroo-saas` and `klyroo-admin` with `dotnet new` and fill, validate, submit and cancel their typed account and customer forms (error summary, focus, ranges, radio group, drawer).

Playwright needs a browser, and the generated apps need a feed with the thirteen repositories packed:

```bash
build/pack-feed.sh /tmp/klyroo-feed                           # once, and again after a change in a library
dotnet build tests/Klyroo.Stack.E2E -c Release                # the site and the nine templates it runs as demos are built first
pwsh tests/Klyroo.Stack.E2E/bin/Release/net11.0/playwright.ps1 install --with-deps chromium
KLYROO_E2E_FEED=/tmp/klyroo-feed dotnet test --project tests/Klyroo.Stack.E2E -c Release --no-build
```

Without PowerShell, use a browser that is already installed: `KLYROO_BROWSER_EXECUTABLE=/usr/bin/google-chrome` (any Chromium-based browser) or `KLYROO_BROWSER_CHANNEL=chrome`; `KLYROO_BROWSER` picks `chromium` (default), `firefox` or `webkit`. Without `KLYROO_E2E_FEED` the two generated-app classes are skipped on a machine and fail in CI. A class runs on its own with `-- --filter-class Klyroo.Stack.E2E.SaasAppTests`. The generated apps are built in a temporary folder with a template hive and a package folder of their own, so nothing of your `dotnet new` templates or global NuGet cache is touched or used. The whole project takes a long time (the component pages alone run in four modes): run the classes of the family you changed.

The project is in `Klyroo.Stack.slnx`, but a plain `dotnet test Klyroo.Stack.slnx` would run it too, so the CI workflow leaves it out of the quick run (`--filter-not-namespace Klyroo.Stack.E2E`) and runs it in the `browser-tests` job, on every push to `main` and by hand (Actions, Run workflow); a pull request does not wait for it.

The job runs `node build/run-browser-tests.mjs --shard 1/4` to `4/4` on four machines (`--list` prints the tests of a part). A failed test runs a second time: failing twice fails the job, passing the second time lists the test as unstable, with its first failure, in the summary of the run. Do not ignore that list: an unstable test is a race in the test or a rare defect of a component. `KLYROO_E2E_CPU_THROTTLE=4` slows the page the way a loaded machine does and often shows which.

### Templates

The projects of the templates reference `Klyroo.Stack` by version, not by path, so they can only be checked against packed packages. The CI job `templates-from-local-feed` runs the two commands that [Verify the templates against local packages](docs/guides.md#verify-the-templates-against-local-packages) describes:

```bash
build/pack-feed.sh /tmp/klyroo-feed
build/verify-templates.sh /tmp/klyroo-feed /tmp/klyroo-apps
```

Run them after a change to a template.

## Documentation sites

The README and `docs/` of every library are published as a site at `https://<short>.klyroo.xyz/`, and those of this repository at https://klyroo.xyz/ with the showcase as its home page (`home: showcase` in `docs/site.yml`). The site is built here, in `docs-site/Klyroo.Docs.Site`, from the files of the library as they are, and each library publishes it with its own `.github/workflows/docs.yml`. See [`docs-site/README.md`](docs-site/README.md) for the settings (`docs/site.yml`), the links and the export.

A few rules keep a README and its site in agreement, in this repository and in every library:

- The site does not render raw HTML, so write plain Markdown.
- The home page reads the `Features` list, the `Packages` table and the `Klyroo ecosystem` table of the README: keep their headings and their shape. The showcase home page of klyroo.xyz also checks each station of its map against a `Features` bullet of the README of its library, so do not rename or remove one without updating `Components/Showcase/NetworkData.cs`.
- A line made only of linked images (the badges, the screenshot, the contributors) is shown on GitHub and left out of the site, which has its own header and demonstration.
- Images use absolute `https://` addresses, and an image stored in a repository is linked through `https://raw.githubusercontent.com/...`: the site does not serve files from the repository.

Preview a library from a folder that holds this repository, `klyroo-ui` and the library:

```bash
dotnet run -c Release --project klyroo-stack/docs-site/Klyroo.Docs.Site -- --repo klyroo-table   # http://localhost:5000/
```

Write the static site the way GitHub Pages will serve it (the export fails on a broken link, anchor or asset):

```bash
dotnet run -c Release --project klyroo-stack/docs-site/Klyroo.Docs.Site -- export --repo klyroo-table --out preview/klyroo-table
python3 -m http.server 8000 --directory preview   # http://localhost:8000/klyroo-table/
```

Change the look or the behavior of every site in `docs-site/`, and the content, the order of the pages and the links of one site in the repository of that library.

### The playground

`playground/Klyroo.Playground` is the interactive playground of the twelve libraries (a standalone Blazor WebAssembly app, published as static files). Build and publish it like this:

```bash
build/publish-playground.sh /tmp/pg/playground            # base path /playground/
python3 -m http.server 8000 --directory /tmp/pg          # http://localhost:8000/playground/
```

Pass a second argument to publish below another path (`/` for a root). The first build downloads the Tailwind CLI, the fonts and the icons into `~/.klyroo`. Pages and layouts of the playground are kept from trimming (`TrimmerRootAssembly`), the libraries are trimmed, and a trim warning is an error because warnings are errors. Every control, panel, tab and code block is a Klyroo.UI or Klyroo.Display component; a new playground takes its knobs from `Shared/Pg*.razor` (they keep their value in the address through `Knobs`) and its code from the C# that builds it, so keep the generated code and the rendered markup in step when you change one. The features a page explains are in `Shell/Tours.cs`: give a new knob a hint, and a new feature an entry there with the knobs that set it up, a "Try it" that you have done in a browser, and its guide. `PlaygroundToursTests` fails when an entry names a knob, a section of the docs or a type that does not exist. The Docs workflow of this repository publishes it below `/playground/` of klyroo.xyz, next to the showcase.

The last step of the script, `build/Klyroo.Playground.Prerender`, renders every page without a browser and writes its HTML into the published files. A page therefore renders once with no JavaScript and with the knobs at their default: call JavaScript only from `OnAfterRenderAsync`, and read a file with the injected `HttpClient`. `Shell/Boot.razor` is the bar and the note that show until the app takes over.

## Rebuild klyroo-stack.css

`src/Klyroo.Stack/wwwroot/klyroo-stack.css` holds the Tailwind utilities that the components of the sister libraries use, minus the rules `klyroo.css` already holds, so an app that references Klyroo.Stack needs no Tailwind build. Rebuild it after a component of Table, Form, Charts, Dashboard, Display, Spreadsheet, Guides or Agent changes its classes, with the sister repositories cloned next to this one:

```bash
build/build-stack-css.sh
```

It runs the Tailwind 4.3.5 binary that Klyroo.UI's `KlyrooTailwind` build downloads (pass another path as the first argument), then `build/dedupe-stack-css.mjs`.

## Workflow

1. **Discuss first** for anything larger than a bug fix: open an issue (or comment on an existing one) so the design is agreed before you write code.
2. **Fork and branch** from `main`. Name the branch after the change: `feat/<short-topic>`, `fix/<short-topic>`, `docs/<short-topic>`, `refactor/...`, `test/...`, `ci/...` or `chore/...`.
3. **Commit** with [Conventional Commits](https://www.conventionalcommits.org/):

   ```text
   <type>(<optional scope>): <summary in the imperative, lower case, no period>

   <body: what and why, wrapped at 100 columns>

   BREAKING CHANGE: <what breaks and how to migrate>   # only when it applies
   ```

   Types: `feat`, `fix`, `docs`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`. A `!` after the type (`feat!:`) or a `BREAKING CHANGE:` footer marks a breaking change.
4. **Open a pull request** against `main` and fill in the template. A draft pull request is a good way to ask for early feedback on a direction.

## What a pull request needs

- **One concern per pull request.** Unrelated refactors or reformatting go in their own pull request.
- **Tests.** A bug fix comes with a test that fails without it; a feature comes with tests of its public behavior. Never delete or disable a test to make a build pass: fix the cause, or explain in the pull request why the test was wrong.
- **Public API.** Every public type and member has XML documentation. A change to a public API is called out in the pull request; a breaking one needs a `BREAKING CHANGE:` footer and an entry in `CHANGELOG.md`.
- **Documentation.** Update `README.md` and `docs/` when behavior or usage changes. Examples must compile against the real API: never document an API that does not exist.
- **Changelog.** Add a line under `## [Unreleased]` in `CHANGELOG.md` for any user-visible change.
- **CI is green**: restore, build, tests, NativeAOT/trimming analyzers where they apply, the templates and packaging.

## Review

A maintainer reviews every pull request. Expect questions about the public API, render modes (Static SSR, Interactive Server, WebAssembly, MAUI Blazor Hybrid), accessibility and NativeAOT compatibility: they are the places where a change that works in one app can break another. At least one maintainer approval and a green CI are required; the pull request is squash-merged, so its title must be a valid Conventional Commit. If a review asks for changes, push new commits to the same branch rather than force-pushing, so the reviewer can see what changed since their last pass.

## Versioning and releases

Klyroo.Stack follows [Semantic Versioning](https://semver.org/). While the version is `0.x`, minor versions may contain breaking changes, always listed in the changelog. [Versioning and migration](docs/versioning.md) has the full policy: what the promise covers and how an API is removed. The version lives in `build/Version.props` (`VersionPrefix` / `VersionSuffix`) and is the same in the thirteen Klyroo repositories, which release together; a CI job checks that they agree. Maintainers release by bumping it in each of them, moving the `Unreleased` changelog entries under the new version, and running `build/tag-release.sh` from klyroo-stack: it checks that every repository is clean, on an up-to-date `main`, at that version and with a changelog section for it, then `--tag` creates the `v<version>` tags without pushing them. Pushing the tags starts the release workflows. Each one waits for the same tag in the sibling repositories and builds them at that tag, checks that the tag matches the version, builds, tests, packs, and waits for approval before publishing to NuGet and creating the GitHub Release.

## Issues

- **Bug**: use the bug template, with the package version, the render mode or platform, and a minimal reproduction.
- **Feature**: use the feature template and describe the problem before the solution.
- **Documentation**: use the documentation template, with the page and what is wrong or missing.
- **Security**: never in a public issue; follow [SECURITY.md](./SECURITY.md).
- **Question**: ask on [Discord](https://klyroo.xyz/discord/) for a quick answer, or in [GitHub Discussions](https://github.com/Klyroo/klyroo-stack/discussions) when the answer should stay findable.

## Recognition

Once your first pull request is merged, your name appears in the [contributor graph](https://github.com/Klyroo/klyroo-stack/graphs/contributors) of the repository, and in the contributors image of the README the next time contrib.rocks refreshes it.

By contributing you agree that your contribution is licensed under the [MIT License](./LICENSE) and that you follow the [Code of Conduct](./CODE_OF_CONDUCT.md).
