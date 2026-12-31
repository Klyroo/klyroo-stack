namespace Klyroo.Playground.Shell;

/// <summary>One library with a playground: the address of its page, its accent (the one of libraries.yml) and where its documentation lives.</summary>
public sealed record LibraryInfo(string Slug, string Name, string Repo, string Accent, string Texture, string Tagline, string Summary)
{
    public const string Domain = "klyroo.xyz";

    public string DocsUrl => $"https://{Slug}.{Domain}/";
    public string GuidesUrl => $"https://{Slug}.{Domain}/guides/";
    public string GettingStartedUrl => $"https://{Slug}.{Domain}/getting-started/";
    public string ApiUrl => $"https://{Slug}.{Domain}/api-reference/";

    /// <summary>The command that adds the package to an app.</summary>
    public string Install => $"dotnet add package {Name} --prerelease";

    /// <summary>What the playground of the library shows, in the order of its list.</summary>
    public IReadOnlyList<Feature> Features => Tours.Of(Slug).Shown;

    /// <summary>What the library does that the playground does not run.</summary>
    public IReadOnlyList<FurtherFeature> Further => Tours.Of(Slug).Further;
}

public static class Libraries
{
    public static readonly IReadOnlyList<LibraryInfo> All =
    [
        new("ui", "Klyroo.UI", "klyroo-ui", "#10b981", "blueprint-grid", "Components with a color mode and a theme",
            "Buttons, badges, alerts, fields, tabs and the rest of the component set, with the knobs a design system exposes: variant, size, color, states, color mode."),
        new("query", "Klyroo.Query", "klyroo-query", "#ff4154", "dot-matrix", "One request for every list",
            "Build a DataListRequest with filters, groups, sorts, paging, search and facets, then read its JSON, its URL form and what it returns from rows in memory."),
        new("db", "Klyroo.DB", "klyroo-db", "#2563eb", "live-rows", "Live LINQ queries over your data",
            "Tasks and people in a client database: sort, join and group them with LINQ, write and see every view follow at once, make the server refuse, or cut the network and send the writes later."),
        new("table", "Klyroo.Table", "klyroo-table", "#00d8ff", "ruled-rows", "A data list with every part",
            "A KlyDataList over 200 rows: search, filters, multi-sort, three paging modes, grouping, a tree, selection with a bulk action, column choice, CSV export."),
        new("form", "Klyroo.Form", "klyroo-form", "#f59e0b", "baseline-grid", "Typed forms from a C# model",
            "Pick a model, turn rules, conditions and DataAnnotations on and off, fill the form and read the typed model and the errors it produces."),
        new("charts", "Klyroo.Charts", "klyroo-charts", "#3b82f6", "plot-grid", "Charts composed from marks and scales",
            "Bars, lines, a histogram, a heatmap and a donut from the same few marks: change the arrangement, the curve, the scale or the transform, and read what the scene tells a screen reader."),
        new("dashboard", "Klyroo.Dashboard", "klyroo-dashboard", "#8b5cf6", "chart-ticks", "Dashboards that load in stages",
            "A dashboard with a filter bar, statistics, charts and a table, staged loading you can slow down, drill-down and the filters in the address."),
        new("display", "Klyroo.Display", "klyroo-display", "#ec4899", "halftone", "Code, secrets, files and media",
            "A code block with 13 languages, line numbers and emphasized lines, a masked secret, a list of files that opens in the preview, and audio and video players with clip and play-limit rules."),
        new("spreadsheet", "Klyroo.Spreadsheet", "klyroo-spreadsheet", "#14b8a6", "cell-grid", "A guided import for messy files",
            "Load a sample CSV or Excel file or your own, map the columns, answer the value questions, review the bad rows and read the typed result."),
        new("guides", "Klyroo.Guides", "klyroo-guides", "#84cc16", "waypoints", "Tours and checklists that show people your app",
            "Start a tour that points at the elements of a page, make a step wait for a click or for your code, leave steps out, and list the guides in a checklist that keeps the progress."),
        new("agent", "Klyroo.Agent", "klyroo-agent", "#6366f1", "node-dots", "A bridge between a model and your UI",
            "A simulated console, with no model and no network: send snapshot, query and act calls as JSON and see the results, the refusals and the confirmation policy."),
        new("hotkey", "Klyroo.Hotkey", "klyroo-hotkey", "#c85b37", "signal-bars", "Cloud browsers, human handoffs and signed webhooks",
            "Run the real HotkeyClient and HotkeyWebhook.VerifyAndRead against an in-browser HTTP simulator: provision persistent browsers, recover from 409 conflicts, create human handoffs, mint live embeds and verify HMAC-SHA256 webhooks."),
    ];

    public static LibraryInfo? Find(string? slug) => All.FirstOrDefault(l => string.Equals(l.Slug, slug, StringComparison.OrdinalIgnoreCase));
}
