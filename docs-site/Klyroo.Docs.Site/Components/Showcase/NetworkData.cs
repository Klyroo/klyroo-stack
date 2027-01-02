namespace Klyroo.Docs.Site.Components.Showcase;

/// <summary>The directions a leg of a line can take from the interchange: the eight compass directions, plus NNW, NNE, SSE and SSW between them.</summary>
public enum Heading { N, NE, E, SE, S, SW, W, NW, NNW, NNE, SSE, SSW }

/// <summary>Which side of the line its station labels sit on, as seen on the page (not along the direction of travel).</summary>
public enum LabelSide { Above, Below, Left, Right }

/// <summary>One straight stretch of a line. <paramref name="Extent"/> is its reach along the main axis of the heading (the horizontal reach of a diagonal), in map units.</summary>
public sealed record Leg(Heading Heading, double Extent);

/// <summary>
/// A station of a line: a feature the library really has. <paramref name="Label"/> is the short name on the map, <paramref name="FeatureTitle"/> the bold title of
/// the bullet of the "Features" list of the README of the library that it stands for (the tests check it there), <paramref name="Text"/> what the bullet says.
/// </summary>
public sealed record Station(string Label, string FeatureTitle, string Text);

/// <summary>A line of the network: the library <paramref name="Repo"/>, the legs that draw it from the interchange, and its stations, in the order of travel.</summary>
/// <param name="Tagline">The tagline of <c>docs/site.yml</c> of the library, as written there.</param>
/// <param name="Package">The NuGet package that the install line of the chapter adds.</param>
/// <param name="Start">How far from the interchange the first station may be, in map units: past the discs of the interchange, and clear of the labels of the lines beside it.</param>
public sealed record MetroLine(string Repo, IReadOnlyList<Leg> Legs, LabelSide Side, string Tagline, string Package, IReadOnlyList<Station> Stations, double Start = 62, string? Install = null)
{
    /// <summary>The short name, <c>table</c> for <c>klyroo-table</c>: the key of the line in addresses, ids and CSS.</summary>
    public string Key => Repo.StartsWith("klyroo-", StringComparison.Ordinal) ? Repo["klyroo-".Length..] : Repo;

    public string InstallCommand => Install ?? $"dotnet add package {Package} --prerelease";
}

/// <summary>One of the four principles of the network, its scope across the libraries, and the proof the repositories give for it.</summary>
public sealed record Pillar(string Title, string Short, string Scope, string Rule, string Proof)
{
    /// <summary>The id of its rule on the page: <c>headless-first</c>.</summary>
    public string Id => Title.ToLowerInvariant().Replace(' ', '-');
}

/// <summary>A <c>dotnet new</c> template of <c>Klyroo.Templates</c>, as the README of klyroo-stack lists it. <paramref name="HasDemo"/>: it runs online, below <c>/demo/</c>.</summary>
public sealed record TemplateInfo(string ShortName, string Kind, string Creates, bool HasDemo = false);

/// <summary>
/// What the showcase says, as data: the twelve lines with their stations, the four principles and the templates. Every line is a library of
/// <c>libraries.yml</c>; every station is a bullet of the README of its library. Nothing here is a number the repositories do not state.
/// </summary>
public static class NetworkData
{
    public const string HotkeyRepo = "klyroo-hotkey";

    public static IReadOnlyList<MetroLine> Lines { get; } =
    [
        new("klyroo-table", [new(Heading.NE, 70), new(Heading.E, 220)], LabelSide.Above,
            "Data lists for Blazor and .NET MAUI Blazor Hybrid", "Klyroo.Table",
            [
                new("Schema", "One schema for search, filters and sort", "A DataListSchema<T> declares which fields sort, filter and search, and requests are sanitized against it before they reach the data."),
                new("URL state", "State in the URL", "Search, filters, sort, page, page size and layout are written to the query string, so Back, shared links and static server rendering work."),
                new("Paging", "Three paging modes", "Numbered pages, keyset cursor paging with an infinite loader, or no paging."),
                new("Selection", "Selection and actions", "A checkbox column, a bulk action bar that can target every result of a query, and per-row actions with confirmation dialogs."),
                new("Columns", "Column control", "Show, hide, reorder, pin and resize columns, with preferences kept in a cookie."),
            ]),
        new("klyroo-query", [new(Heading.E, 230), new(Heading.SE, 30), new(Heading.E, 30)], LabelSide.Below,
            "A typed query model for data lists in .NET", "Klyroo.Query",
            [
                new("Typed schema", "Typed schema", "Sortable fields, filters, search fields and defaults are declared with expressions such as c => c.Country!.Name, so there are no field names to mistype."),
                new("Filter tree", "Filter tree", "Five filter kinds, 13 operators, nested AND/OR groups, and an include-empty flag on a rule."),
                new("Facets", "Paging and facets", "Offset paging, keyset cursor paging with a stable sort, and option counts per filter."),
                new("Validation", "Request validation", "Sanitize drops unknown keys, operators the filter does not allow, malformed values and oversized pages before a request reaches your data."),
            ], Start: 75),
        new("klyroo-form", [new(Heading.N, 280), new(Heading.NE, 50), new(Heading.N, 16)], LabelSide.Right,
            "Schema-driven forms, validation and wizards for .NET developers, with a headless engine and Blazor components", "Klyroo.Form",
            [
                new("Fields", "Typed schema", "Fields are declared from the members of a C# class, and a field of the wrong kind does not compile."),
                new("Rules", "Validation", "Required and required-when checks, number bounds, typed Rule and RuleAsync rules with a pending state, four validation modes and three triggers."),
                new("Steps", "Wizards and pages", "Multi-step forms with skippable steps and async before-next hooks, and sectioned pages that show a completion status per section."),
                new("Drafts", "Unsaved changes", "KlyFormNavigationGuard blocks navigation while the form is dirty, and ExportDraft() and RestoreDraft() keep a draft across a reload."),
            ], Start: 155),
        new("klyroo-guides", [new(Heading.NNE, 205), new(Heading.E, 185)], LabelSide.Above,
            "Product tours and getting started checklists for Blazor", "Klyroo.Guides",
            [
                new("Tours", "Step-by-step tours", "KlyGuideProvider darkens the page except for the target of the step, scrolls to it, and places a card on the side that has room."),
                new("Pages", "Pages and automatic starts", "A step goes to its Route, and a guide with AutoStart opens once per user on the page of its first step."),
                new("Actions", "Learning by doing", "A step moves on with the Next button, a click on its target, or a call from your code when the work is done."),
                new("Checklist", "Getting started checklist", "KlyGuideChecklist lists the guides with a progress bar and a button to start, continue or see each one again."),
            ]),
        new("klyroo-hotkey", [new(Heading.NNW, 160), new(Heading.N, 175)], LabelSide.Left,
            "Cloud browsers and human handoffs from .NET", "Klyroo.Hotkey",
            [
                new("Profiles", "Browser profiles", "Provision a cloud browser per user using your authenticated user's stable external ID."),
                new("Handoffs", "Human handoffs", "Send an expiring link to the authorized person who can complete a sign-in or confirmation."),
                new("Live view", "Live views", "Embed an authorized browser from an origin allowed by the workspace."),
                new("Events", "Signed events", "Verify the HMAC-SHA256 signature over the raw webhook bytes before resuming a workflow."),
            ], Install: "dotnet pack src/Klyroo.Hotkey -c Release -o artifacts"),
        new("klyroo-dashboard", [new(Heading.NW, 55), new(Heading.W, 205)], LabelSide.Above,
            "Analytical dashboards for .NET developers", "Klyroo.Dashboard",
            [
                new("Stages", "Staged loading", "A resource is Essential, Background or Deferred, and a new load cancels the one it supersedes."),
                new("Block states", "Per-block states", "Every block shows a skeleton while loading, the error with a retry button, and an empty state, so one failing query leaves the rest of the page intact."),
                new("Drill-down", "Drill-down", "OnSelect on bars and charts and OnRowClick on tables and lists hand the pick to your code, with real buttons the keyboard reaches."),
                new("Blocks", "Eleven blocks on a grid of 12 columns by default", "Stat, stats, gauge, bars, chart, plot, list, table, details, feed and alerts, wrapped by a page, a grid and a card."),
            ]),
        new("klyroo-agent", [new(Heading.W, 290)], LabelSide.Below,
            "A semantic bridge that lets AI agents read and operate Klyroo forms, dashboards and spreadsheet imports", "Klyroo.Agent",
            [
                new("Snapshot", "Snapshot", "Lists every registered component with a stable reference, its label, current value and the actions it accepts."),
                new("Query", "Query", "Lists the choices of a select or filter, filtered by text, without opening a popup."),
                new("Act", "Act", "Runs named actions such as setValue, toggle, submit and nextStep by reference or label, and reports why a step failed."),
                new("Permissions", "Permission gate", "AllowPolicy and a per-call allow callback can refuse any step, and steps that need confirmation are refused when no policy is set."),
            ]),
        new("klyroo-spreadsheet", [new(Heading.SW, 110), new(Heading.W, 170)], LabelSide.Below,
            "Import CSV, TSV, Excel and pasted spreadsheet data into a .NET application", "Klyroo.Spreadsheet",
            [
                new("Header detection", "Header and sheet detection", "Scans the first 20 rows of a sheet and picks the row where most schema columns match, so title rows above the header are skipped."),
                new("Column matching", "Forgiving column matching", "Compares headers ignoring case, accents, extra spaces and a trailing asterisk, against the column key, its label and its aliases."),
                new("Typed rules", "Typed parsing and rules", "Text, number, date, boolean and select columns, with built-in Email, Pattern, Min, Max and Between rules and custom rules."),
                new("Review", "Inline correction", "Edits cells, discards and restores rows, and filters the review by tab, severity, issue and text, without touching the source file."),
            ]),
        new("klyroo-charts", [new(Heading.SSW, 80), new(Heading.SW, 75), new(Heading.S, 180)], LabelSide.Left,
            "Composable charts for .NET developers", "Klyroo.Charts",
            [
                new("Marks", "A grammar, not a list of kinds", "21 mark factories over shared scales. Each mark has its own rows and typed lambdas, so marks over different data share one chart."),
                new("Renderers", "One definition, three renderers", "SVG in Blazor, a native canvas in .NET MAUI without a web view, and a standalone SVG file for a report, an e-mail or a test."),
                new("Access", "Accessible by default", "A generated description, a data table, keyboard navigation with announcements, and series that differ by dash, symbol and texture as well as by color."),
                new("Scales", "Scales that read well", "Linear, log, square root, symlog, time, band and point, with round ticks in the culture of the page and labels that never overlap."),
            ]),
        new("klyroo-display", [new(Heading.S, 260)], LabelSide.Left,
            "Code highlighting, file preview and media players for Blazor", "Klyroo.Display",
            [
                new("Players", "Audio and video players with clip and play-limit rules", "KlyAudioPlayer and KlyVideoPlayer play a clip window of a file, enforce a play quota and a non-seekable timeline, and report each play through callbacks."),
                new("Code", "Syntax highlighting", "KlyCodeBlock colors 13 languages from its CodeLanguage, with line numbers and emphasized lines."),
                new("Secrets", "Secret values", "KlySecretBlock masks all but the last characters, with a Reveal toggle and a copy button."),
                new("Preview", "File list and preview overlay", "KlyFileList opens its files as a gallery in the overlay of KlyFilePreviewProvider: PDF, images, video, audio, CSV, Markdown and text."),
            ], Start: 120),
        new("klyroo-db", [new(Heading.SSE, 170), new(Heading.S, 160)], LabelSide.Right,
            "A client database with live LINQ queries for .NET", "Klyroo.DB",
            [
                new("Live LINQ", "Live LINQ queries", "Queries with where, join, group by and orderby stay up to date: a change updates the rows it concerns, and the query does not run again."),
                new("Writes", "Optimistic writes", "Insert, Update and Delete show at once, are sent by your handlers, and are rolled back when the server refuses them."),
                new("Sources", "Any source", "A request, a server push such as SignalR or gRPC, rows that stay in the app, or a source of your own."),
                new("Offline", "Offline", "Rows are there at startup without a network, and writes wait on the device until the server takes them."),
            ]),
        new("klyroo-ui", [new(Heading.SE, 195), new(Heading.S, 148)], LabelSide.Right,
            "Accessible Blazor components styled with Tailwind CSS v4", "Klyroo.UI",
            [
                new("Components", "159 components", "Elements, form controls, overlays, navigation, data, read-only blocks, layout, page sections, dashboards, chat and a rich text editor."),
                new("Render modes", "Every render mode", "The same markup in static server rendering, Interactive Server, WebAssembly and Auto, because UI state lives in custom elements in the browser."),
                new("Theme", "Design tokens and palettes", "Map the semantic colors to any Tailwind palette in C#, with the contrast rules checked, or override --klyroo-* CSS variables."),
                new("Icons", "Build-time icons and fonts", "Any Iconify icon works by name and fonts are self-hosted, with no request to a third party when the page runs."),
            ]),
    ];

    public static IReadOnlyList<Pillar> Pillars { get; } =
    [
        new("Headless first", "Headless first",
            "Domain engines & backend client (Klyroo.UI is the component layer)",
            "Business logic and backend clients carry no UI dependency; Blazor and MAUI packages stay thin shells over them.",
            "Klyroo.Stack.Core bundles the ten .Core engines with no Razor or ASP.NET Core dependency (IsAotCompatible and IsTrimmable), and Klyroo.Hotkey runs purely on the server."),
        new("Typed end to end", "Typed end to end",
            "All 12 libraries",
            "Schemas, component parameters and API contracts are typed C#, so a name or shape you mistype does not compile.",
            "Klyroo.Form and Klyroo.Query bind fields with C# expressions such as c => c.Country!.Name, Klyroo.Agent exchanges typed AgentValue records, and Klyroo.Hotkey types every browser, handoff and webhook contract."),
        new("Every render mode", "Every render mode",
            "UI & Blazor libraries (Klyroo.Hotkey stays server-side)",
            "UI libraries target Static SSR, Interactive Server, WebAssembly, Auto, MAUI Blazor Hybrid and native .NET MAUI.",
            "This page is rendered once as static HTML with no circuit and no WebAssembly. Seven libraries also ship native C# MAUI views with no WebView, while Klyroo.Hotkey stays behind your backend API."),
        new("Operable by AI", "Operable by AI",
            "Klyroo.Agent · Klyroo.Hotkey · Klyroo.Stack.Mcp",
            "Coding agents read machine-readable docs, UI agents drive typed controllers, and Hotkey hands external browser steps to a human.",
            "Klyroo.Stack.Mcp serves Klyroo.UI and ecosystem docs over stdio, Klyroo.Agent lets an agent snapshot, query and act on controllers, and Klyroo.Hotkey manages cloud browsers with expiring human handoffs."),
    ];

    public static IReadOnlyList<TemplateInfo> Templates { get; } =
    [
        new("klyroo-saas", "Web", "A Blazor Web App for a SaaS product: a header with navigation and a color mode button, a dashboard, a filterable accounts list with a form drawer, and a usage page of display blocks."),
        new("klyroo-admin", "Web", "A Blazor Web App for a back office, on a database in the browser: dashboards and reports, tables of customers and orders to edit in place, forms, a spreadsheet import, an assistant, guided tours, and changes that wait for the network.", HasDemo: true),
        new("klyroo-headless", "Console", "A console app with PublishAot that uses Klyroo.Stack.Core only."),
        new("klyroo-maui", "MAUI", "A .NET MAUI Blazor Hybrid app for Android, iOS, Mac Catalyst and Windows."),
    ];
}
