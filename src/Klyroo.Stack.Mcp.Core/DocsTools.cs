using System.ComponentModel;
using System.Reflection;
using System.Text;
using Klyroo.Stack.Mcp.Model;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Klyroo.Stack.Mcp;

/// <summary>
/// The tools of the Klyroo.UI MCP server. Every tool is read-only and
/// answers in Markdown (JSON for component metadata). Unknown names fail with a message that lists the closest matches.
/// </summary>
[McpServerToolType]
public sealed class DocsTools(DocsService docs)
{
    /// <summary>The names of every tool of this class.</summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. typeof(DocsTools).GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(m => m.GetCustomAttribute<McpServerToolAttribute>()?.Name)
            .OfType<string>()];

    /// <summary>Tool <c>search-components</c>: finds components by name, family, alternate name or intent.</summary>
    /// <param name="query">A name, family or description of the need; omit to list every component.</param>
    /// <param name="group">Restricts the search to one family.</param>
    /// <param name="limit">Most results for a query.</param>
    /// <returns>A Markdown list.</returns>
    /// <exception cref="McpException">The family does not exist.</exception>
    [McpServerTool(Name = "search-components", Title = "Search components", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Find Klyroo.UI components by name, family, alternate name (dialog = Modal) or intent (\"date picker\", \"confirm before deleting\"). Exact names rank first. Without a query it lists every component by family.")]
    public string SearchComponents(
        [Description("A name, an alternate name, a family or a description of what you need. Omit to list all components.")] string? query = null,
        [Description("Restrict to a family: Elements, Form, Overlay, Navigation, Data, Layout, Page, Dashboard, Chat or Editor.")] string? group = null,
        [Description("Maximum number of results for a query (default 10).")] int limit = 10)
    {
        if (!string.IsNullOrWhiteSpace(group) && !docs.Bundle.Groups.Contains(group.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            throw new McpException($"Unknown family '{Quote(group)}'. Use one of: {string.Join(", ", docs.Bundle.Groups)}.");
        }

        var sb = new StringBuilder();
        if (string.IsNullOrWhiteSpace(query))
        {
            var all = docs.SearchComponents(null, group).Select(h => h.Item).ToList();
            sb.Append($"{all.Count} components of Klyroo.UI {docs.Bundle.Version}. Use `get-component` for the details of one.\n");
            foreach (var family in docs.Bundle.Groups)
            {
                var inFamily = all.Where(c => c.Group == family).ToList();
                if (inFamily.Count == 0) continue;
                sb.Append($"\n## {family}\n\n");
                foreach (var c in inFamily) sb.Append(Line(c));
            }
            return sb.ToString();
        }

        var hits = docs.SearchComponents(query, group, limit);
        if (hits.Count == 0)
        {
            sb.Append($"No component matches \"{Quote(query)}\". Try another word, or list them all by calling this tool without a query.\n");
            return sb.ToString();
        }
        sb.Append($"{hits.Count} component(s) for \"{Quote(query)}\", best first:\n\n");
        foreach (var hit in hits) sb.Append(Line(hit.Item));
        return sb.ToString();
    }

    /// <summary>Tool <c>get-component</c>: the documentation of one component, by section.</summary>
    /// <param name="name">A component name or slug.</param>
    /// <param name="sections">Comma-separated sections (usage, examples, api, theme).</param>
    /// <returns>A Markdown page.</returns>
    /// <exception cref="McpException">The component or a section is unknown.</exception>
    /// <param name="maxChars">The most characters to return; <see cref="DefaultMaxChars"/> when null.</param>
    /// <param name="offset">Where to start in the page, from the note of a truncated answer.</param>
    [McpServerTool(Name = "get-component", Title = "Get a component", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("The documentation of one component as Markdown, by section: usage (description and a minimal example), examples (every example with its source), api (parameters, events, slots, Ui slots), theme (slots, variants and defaults to restyle it). A long page ends with a note that says the offset to continue from.")]
    public string GetComponent(
        [Description("A component name or slug: Button, KlyButton, dropdown-menu.")] string name,
        [Description("Comma-separated sections: usage, examples, api, theme. Default: usage,examples,api.")] string? sections = null,
        [Description("The most characters to return (default 60000). A longer page ends with a note that gives the offset of the rest.")] int? maxChars = null,
        [Description("Where to start, from the note of a truncated answer. Default 0.")] int offset = 0)
    {
        var component = Resolve(name);
        var wanted = ParseSections(sections);
        return Paginate(ComponentMarkdown.Page(component, wanted, docs.SiteUrl), maxChars, offset);
    }

    /// <summary>Tool <c>get-component-metadata</c>: parameters, events and slots of a component as JSON.</summary>
    /// <param name="name">A component name or slug.</param>
    /// <param name="full">True for full objects instead of the compact form.</param>
    /// <returns>A JSON document.</returns>
    /// <exception cref="McpException">The component is unknown.</exception>
    [McpServerTool(Name = "get-component-metadata", Title = "Get component metadata", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("The parameters, events, slots and Ui slots of a component as JSON, without prose. Compact by default (one string per member: Name: type = default); pass full:true for descriptions, allowed values, required and bindable flags and the theme slots and variants.")]
    public string GetComponentMetadata(
        [Description("A component name or slug.")] string name,
        [Description("Return full objects instead of the compact form.")] bool full = false) =>
        ComponentMarkdown.Metadata(Resolve(name), full);

    /// <summary>Tool <c>list-examples</c>: lists examples by component or by words of their title.</summary>
    /// <param name="component">A component name or slug.</param>
    /// <param name="query">Words that must all appear in the example text.</param>
    /// <returns>A Markdown list.</returns>
    /// <exception cref="McpException">The component is unknown.</exception>
    [McpServerTool(Name = "list-examples", Title = "List examples", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the live examples of the docs site, with the id to pass to `get-example`. Filter by component, or by words of the title.")]
    public string ListExamples(
        [Description("A component name or slug. Omit for every example.")] string? component = null,
        [Description("Words to look for in the example id, title and description.")] string? query = null)
    {
        var items = docs.AllExamples.ToList();
        if (!string.IsNullOrWhiteSpace(component))
        {
            var match = Resolve(component);
            items = [.. items.Where(i => i.Component.Slug == match.Slug)];
        }
        if (!string.IsNullOrWhiteSpace(query))
        {
            var words = Quote(query).ToLowerInvariant().Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries).Take(DocsService.MaxQueryTokens).ToArray();
            items = [.. items.Where(i =>
            {
                var haystack = $"{i.Example.Id} {i.Example.Title} {i.Example.Description} {i.Component.Name}".ToLowerInvariant();
                return words.All(haystack.Contains);
            })];
        }
        if (items.Count == 0) return "No example matches. Call this tool without arguments to list them all.\n";

        var sb = new StringBuilder($"{items.Count} example(s). Pass an id to `get-example` for the source.\n");
        foreach (var group in items.GroupBy(i => i.Component.Slug))
        {
            sb.Append($"\n## {group.First().Component.Name}\n\n");
            foreach (var (_, example) in group)
            {
                sb.Append($"- `{example.Id}`: {example.Title}{(example.Description is null ? "" : $". {example.Description}")}\n");
            }
        }
        return sb.ToString();
    }

    /// <summary>Tool <c>get-example</c>: the Razor source of one example.</summary>
    /// <param name="name">An example id; the <c>Example</c> suffix is optional.</param>
    /// <returns>Markdown that holds the source.</returns>
    /// <exception cref="McpException">No example has that id.</exception>
    [McpServerTool(Name = "get-example", Title = "Get an example", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("The Razor source of one example of the docs site. Examples are complete components: copy them and change the content.")]
    public string GetExample(
        [Description("An example id from `list-examples` or `get-component`, such as ButtonVariantsExample (the Example suffix is optional).")] string name)
    {
        var found = docs.FindExample(name);
        if (found is null)
        {
            var close = docs.CloseExamples(name);
            throw new McpException($"No example named '{Quote(name)}'." + (close.Count == 0
                ? " Call `list-examples` to see them all."
                : $" Did you mean: {string.Join(", ", close.Select(c => c.Example.Id))}?"));
        }
        var (component, example) = found.Value;
        var sb = new StringBuilder($"# {example.Title} ({example.Id})\n\nComponent: {component.Name} ({ComponentMarkdown.Link(component, docs.SiteUrl)})\n\n");
        if (example.Description is not null) sb.Append($"{example.Description}\n\n");
        sb.Append(ComponentMarkdown.Fence(example.Source));
        return sb.ToString();
    }

    /// <summary>Tool <c>search-documentation</c>: full-text search of the guides and component pages.</summary>
    /// <param name="query">What to look for.</param>
    /// <param name="section">guides, components or all.</param>
    /// <param name="limit">Most results.</param>
    /// <returns>A Markdown list of paths and snippets.</returns>
    /// <exception cref="McpException">The section is not one of the accepted values.</exception>
    [McpServerTool(Name = "search-documentation", Title = "Search the documentation", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Full-text search of the guides (installation, theming, render modes, AI tooling) and of the component pages. Returns paths to pass to `get-documentation-page`.")]
    public string SearchDocumentation(
        [Description("What to look for.")] string query,
        [Description("Where to look: guides, components or all (default).")] string? section = null,
        [Description("Maximum number of results (default 8).")] int limit = 8)
    {
        if (!string.IsNullOrWhiteSpace(section) && !new[] { "all", "guides", "guide", "components", "component" }.Contains(section.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            throw new McpException($"Unknown section '{Quote(section)}'. Use guides, components or all.");
        }
        var hits = docs.SearchDocumentation(query, section, limit);
        if (hits.Count == 0) return $"Nothing found for \"{Quote(query)}\". Pages: {string.Join(", ", docs.Bundle.Guides.Select(g => g.Path))}, and /components/{{slug}}.\n";

        var sb = new StringBuilder($"{hits.Count} result(s) for \"{Quote(query)}\":\n\n");
        foreach (var hit in hits)
        {
            var passage = hit.Item;
            sb.Append($"- `{passage.Path}`: {passage.Title}{(passage.Heading is null ? "" : $" > {passage.Heading}")} ({passage.Kind}). {DocsService.Snippet(passage.Text, Quote(query))}\n");
        }
        return sb.ToString();
    }

    /// <summary>Tool <c>get-documentation-page</c>: a guide or component page as Markdown.</summary>
    /// <param name="path">The page path, such as <c>/docs/theming</c> or <c>/components/button</c>.</param>
    /// <param name="headings">Comma-separated headings to keep (guides only).</param>
    /// <returns>The Markdown page.</returns>
    /// <exception cref="McpException">The page, component or headings do not exist.</exception>
    /// <param name="maxChars">The most characters to return; <see cref="DefaultMaxChars"/> when null.</param>
    /// <param name="offset">Where to start in the page, from the note of a truncated answer.</param>
    [McpServerTool(Name = "get-documentation-page", Title = "Get a documentation page", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("A page of the docs site as Markdown: a guide (/docs/installation, /docs/theming, /docs/render-modes, /docs/mcp...) or a component page (/components/button). Pass headings to get only some sections of a guide. A long page ends with a note that says the offset to continue from.")]
    public string GetDocumentationPage(
        [Description("The path of the page: /docs/theming, theming, /components/button, or a library page such as /form/docs/guides.")] string path,
        [Description("Comma-separated headings to keep (guides only), matched by substring.")] string? headings = null,
        [Description("The most characters to return (default 60000). A longer page ends with a note that gives the offset of the rest.")] int? maxChars = null,
        [Description("Where to start, from the note of a truncated answer. Default 0.")] int offset = 0) =>
        Paginate(DocumentationPage(path, headings), maxChars, offset);

    private string DocumentationPage(string path, string? headings)
    {
        var trimmed = (path ?? "").Trim();
        if (trimmed.TrimStart('/').StartsWith("components/", StringComparison.OrdinalIgnoreCase))
        {
            var component = Resolve(trimmed[(trimmed.IndexOf("components/", StringComparison.OrdinalIgnoreCase) + "components/".Length)..]);
            return ComponentMarkdown.Page(component, ["usage", "examples", "api"], docs.SiteUrl);
        }

        var guide = docs.FindGuide(trimmed);
        if (guide is null)
        {
            throw new McpException($"No page at '{Quote(path)}'. Guides: {string.Join(", ", docs.Bundle.Guides.Select(g => g.Path))}. Library pages: {string.Join(", ", docs.Bundle.LibraryDocs.Select(g => g.Path))}. Component pages: /components/{{slug}} (see `search-components`).");
        }

        var markdown = guide.Markdown;
        var wanted = ToolFilter.Parse(headings);
        if (wanted is not null)
        {
            var filtered = MarkdownSections.Filter(markdown, wanted);
            if (filtered is null)
            {
                throw new McpException($"No heading of {guide.Path} matches '{Quote(headings)}'. Headings: {string.Join("; ", MarkdownSections.Headings(markdown))}.");
            }
            markdown = $"# {guide.Title}\n\n{filtered}";
        }
        return $"Source: {guide.Path}\n\n{markdown}";
    }

    /// <summary>Tool <c>search-icons</c>: searches the built-in Lucide icons.</summary>
    /// <param name="query">A word of the icon name; omit to list them.</param>
    /// <param name="limit">Most results.</param>
    /// <returns>A Markdown list.</returns>
    [McpServerTool(Name = "search-icons", Title = "Search icons", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Searches the Lucide icons built into Klyroo.UI, usable as `<KlyIcon Name=\"search\" />` (or `i-lucide-search`, `lucide:search`) with no setup. Any other Iconify icon (200,000+ in 280 collections, browse https://icones.js.org) works by name too, as `i-{collection}-{name}` or `{collection}:{name}` (`ph:house`, `mdi:home`, `simple-icons:github`): the app's build downloads the icons it writes as literals and bundles them (see the Icons guide). The icons components draw (close, check, chevrons...) are replaced with `o.Icons.Close = \"ph:x\"` in AddKlyrooUi.")]
    public string SearchIcons(
        [Description("A word of the icon name. Omit to list the built-in icons.")] string? query = null,
        [Description("Maximum number of results (default 30).")] int limit = 30)
    {
        var icons = docs.SearchIcons(query, Math.Max(1, limit));
        if (icons.Count == 0) return $"No built-in icon matches \"{Quote(query)}\". {docs.Bundle.Icons.Count} Lucide icons are built in (call this tool without a query to list them), and any icon of the other Iconify collections works by name (`ph:house`, `i-mdi-home`): search them at https://icones.js.org and write the name as a literal, the build bundles it (Icons guide).\n";
        return $"{icons.Count} of {docs.Bundle.Icons.Count} built-in Lucide icons. Use `<KlyIcon Name=\"name\" />`. Any other Iconify icon works by name as `prefix:name` or `i-prefix-name` (`ph:house`, `simple-icons:github`), bundled at build time when written as a literal; custom SVGs come from a `KlyrooIconCollection` folder or `KlyrooOptions.Icons.Register`.\n\n"
            + string.Join('\n', icons.Select(i => $"- {i}")) + "\n";
    }

    /// <summary>Tool <c>get-installation-guide</c>: setup steps for one render mode and one stylesheet mode.</summary>
    /// <param name="renderMode">auto, server, wasm or ssr.</param>
    /// <param name="css">precompiled or tailwind.</param>
    /// <returns>A Markdown guide.</returns>
    [McpServerTool(Name = "get-installation-guide", Title = "Get the installation guide", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Step-by-step setup of Klyroo.UI in a Blazor app, for one render mode and one CSS mode: package, AddKlyrooUi registration (server and client), stylesheet, imports.")]
    public string GetInstallationGuide(
        [Description("auto (default), server, wasm or ssr (static server rendering).")] string? renderMode = null,
        [Description("precompiled (default, no Tailwind in the app) or tailwind (Tailwind v4 compiled by your app).")] string? css = null) =>
        InstallationGuide.Render(renderMode, css, docs.Bundle.Version);

    /// <summary>Tool <c>resolve-module</c>: which library, packages and template own a component, a controller, a package or a template.</summary>
    /// <param name="name">A component or controller (<c>KlyDataList</c>, <c>DashboardController</c>), a library (<c>Klyroo.Table</c>), a package, a repository (<c>klyroo-form</c>) or a template (<c>klyroo-admin</c>).</param>
    /// <returns>A Markdown answer: the owner, how to install it, the template that shows it, its skill and its documentation pages.</returns>
    /// <exception cref="McpException">Nothing in the catalog matches the name.</exception>
    [McpServerTool(Name = "resolve-module", Title = "Resolve the module that owns a name", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Which Klyroo library, packages, dotnet new template and documentation pages own a component, controller, package, repository or template name (KlyDataList, DashboardController, FormService, Klyroo.Spreadsheet, klyroo-admin). Use it first when you do not know which library to read about or install.")]
    public string ResolveModule(
        [Description("A component or controller name (KlyDataList, DashboardController), a library or package (Klyroo.Table, Klyroo.Form.Core), a repository (klyroo-form) or a template short name (klyroo-admin).")] string name)
    {
        var query = (name ?? "").Trim();
        if (query.Length == 0) throw new McpException("Give a component, package, repository or template name. " + Known());

        // A template is not a module: describe it by the libraries it is the best showcase of.
        var showing = KlyrooStackCatalog.Modules.Where(m => string.Equals(m.TemplateShortName, query, StringComparison.OrdinalIgnoreCase)).ToList();
        if (showing.Count > 0)
        {
            var sb = new StringBuilder($"# Template `{showing[0].TemplateShortName}`\n\n");
            sb.Append($"A `dotnet new` template of the Klyroo.Templates package: `dotnet new install Klyroo.Templates --prerelease`, then `dotnet new {showing[0].TemplateShortName} -n MyApp`.\n\n");
            sb.Append("It is the template that shows these libraries:\n\n");
            foreach (var m in showing) sb.Append($"- {m.Name} (`{m.Id}`): {m.Summary}\n");
            sb.Append("\nDocumentation: `/stack/docs/guides` (section \"Start a project from a template\").\n");
            return sb.ToString();
        }

        var how = "catalog name";
        var module = KlyrooStackCatalog.ResolveComponentModule(query);
        if (module is not null) how = $"`{query.Split('<')[0].Trim()}` is one of its main types";
        module ??= KlyrooStackCatalog.GetModule(query);
        if (module is not null && how == "catalog name") how = "its repository, library or package name";

        if (module is null && docs.FindComponent(query) is { } component)
        {
            // A component the catalog does not list by name: the docs bundle knows the package that ships it, and a component with no package is Klyroo.UI's own.
            var package = component.Package ?? "Klyroo.UI";
            module = KlyrooStackCatalog.GetModule(package);
            how = $"`{component.Name}` is a component page of the docs, shipped in `{package}`";
        }

        module ??= KlyrooStackCatalog.Modules.FirstOrDefault(m =>
            m.KeyComponents.Any(c => c.Contains(query.Split('<')[0].Trim(), StringComparison.OrdinalIgnoreCase)) && query.Length >= 4);
        if (module is not null && how == "catalog name") how = "a main type or name that contains it";

        if (module is null)
        {
            throw new McpException($"No library of the Klyroo ecosystem lists '{Quote(name)}'. {Known()} For a Klyroo.UI component use `search-components`; for any other word use `search-documentation`.");
        }

        var slug = module.RepositoryPath.StartsWith("klyroo-", StringComparison.Ordinal) ? module.RepositoryPath["klyroo-".Length..] : module.RepositoryPath;
        var inStack = MetaPackageModules.Contains(module.Id);
        var text = new StringBuilder($"# {module.Name} (`{module.Id}`)\n\n");
        text.Append($"Matched because {how}.\n\n{module.Summary}\n\n");
        text.Append("## Packages\n\n");
        if (string.Equals(module.CorePackage, module.UiPackage, StringComparison.Ordinal))
        {
            // One package that is neither a Blazor package nor a headless one besides (Klyroo.Hotkey, a server-side client).
            text.Append($"- Package: `{module.UiPackage}`: `dotnet add package {module.UiPackage} --prerelease`\n");
        }
        else
        {
            text.Append($"- Blazor: `{module.UiPackage}`: `dotnet add package {module.UiPackage} --prerelease`\n");
            text.Append(module.CorePackage is { } core
                ? $"- Headless: `{core}`: `dotnet add package {core} --prerelease`\n"
                : "- Headless: none\n");
        }
        if (module.AddOnPackages is { Count: > 0 } addOns)
        {
            foreach (var addOn in addOns) text.Append($"- Add-on, not in `Klyroo.Stack`: `{addOn}`: `dotnet add package {addOn} --prerelease`\n");
        }
        text.Append(inStack
            ? "- Everything at once: `Klyroo.Stack` with `services.AddKlyrooStack()`; headless, `Klyroo.Stack.Core`.\n\n"
            : $"- {module.Name} is not part of `Klyroo.Stack` or `Klyroo.Stack.Core`: add its package on its own.\n\n");
        if (module.Id == "klyroo-db")
        {
            text.Append("`AddKlyrooStack()` does not register a database, because it is a class of your app: derive it from `LiveDb`, then call `services.AddKlyrooDB<AppDb>()`.\n\n");
        }
        text.Append("## Where to start\n\n");
        text.Append($"- Template that shows it: `{module.TemplateShortName}` (`dotnet new {module.TemplateShortName} -n MyApp`).\n");
        text.Append($"- Main types: {string.Join(", ", module.KeyComponents.Select(c => $"`{c}`"))}.\n");
        text.Append($"- Agent skill: `{module.SkillPath}`.\n");
        if (module.Id != "klyroo-ui")
        {
            text.Append($"- Documentation pages: `/{slug}/docs/getting-started`, `/{slug}/docs/guides`, `/{slug}/docs/api-reference` (read them with `get-documentation-page`).\n");
        }
        if (module.LandingPagePath.Length > 0) text.Append($"- Page of the docs site: `{module.LandingPagePath}`.\n");
        return text.ToString();
    }

    /// <summary>
    /// The libraries the <c>Klyroo.Stack</c> meta-package references, by catalog id. <c>AddKlyrooStack</c> registers them, except the database of Klyroo.DB, which is a class of the app. A test keeps
    /// it equal to the project references of <c>Klyroo.Stack.csproj</c>.
    /// </summary>
    internal static readonly IReadOnlySet<string> MetaPackageModules = new HashSet<string>(StringComparer.Ordinal)
    {
        "klyroo-ui", "klyroo-query", "klyroo-db", "klyroo-table", "klyroo-form", "klyroo-charts", "klyroo-dashboard", "klyroo-display", "klyroo-spreadsheet", "klyroo-guides", "klyroo-agent",
    };

    /// <summary>The most characters <c>get-component</c> and <c>get-documentation-page</c> return when the client does not say: about 15,000 tokens.</summary>
    public const int DefaultMaxChars = 60_000;

    /// <summary>
    /// One page of a long answer: at most <paramref name="maxChars"/> characters from <paramref name="offset"/>, cut at the end of a
    /// line when one is in the second half of the page, followed by a note with the offset of the rest.
    /// </summary>
    internal static string Paginate(string text, int? maxChars, int offset)
    {
        var max = maxChars ?? DefaultMaxChars;
        if (max < 1) throw new McpException($"maxChars must be at least 1; it was {max}.");
        if (offset < 0 || (offset > 0 && offset >= text.Length))
        {
            throw new McpException($"offset must be between 0 and {Math.Max(0, text.Length - 1)}: the page has {text.Length} characters; it was {offset}.");
        }
        if (text.Length - offset <= max) return offset == 0 ? text : text[offset..];

        var end = offset + max;
        var newline = text.LastIndexOf('\n', end - 1, max / 2);
        if (newline >= 0) end = newline + 1;
        return $"{text[offset..end]}\n\n[Truncated: characters {offset} to {end} of {text.Length}. Call again with offset={end} for the rest.]";
    }

    /// <summary>The start of a text the client sent, to quote it in an answer: a huge argument does not come back whole.</summary>
    internal static string Quote(string? text) =>
        text is null ? "" : text.Length <= DocsService.MaxQueryLength ? text : string.Concat(text.AsSpan(0, DocsService.MaxQueryLength), "...");

    private static string Known() =>
        "Libraries: " + string.Join(", ", KlyrooStackCatalog.Modules.Select(m => $"{m.Name} ({m.Id})")) + ". Templates: " +
        string.Join(", ", KlyrooStackCatalog.Modules.Select(m => m.TemplateShortName).Distinct()) + ".";

    private BundleComponent Resolve(string? name)
    {
        var component = docs.FindComponent(name);
        if (component is not null) return component;
        var close = docs.CloseComponents(name ?? "");
        throw new McpException($"No component named '{Quote(name)}'." + (close.Count == 0
            ? " Call `search-components` to see them all."
            : $" Did you mean: {string.Join(", ", close.Select(c => c.Name))}? (`search-components` finds components by intent.)"));
    }

    private static IReadOnlyList<string> ParseSections(string? sections)
    {
        if (string.IsNullOrWhiteSpace(sections)) return ["usage", "examples", "api"];
        var wanted = ToolFilter.Parse(sections)!.Select(s => s.ToLowerInvariant()).Distinct().ToList();
        var unknown = wanted.Where(s => !ComponentMarkdown.Sections.Contains(s)).ToList();
        if (unknown.Count > 0)
        {
            throw new McpException($"Unknown section(s): {string.Join(", ", unknown)}. Use: {string.Join(", ", ComponentMarkdown.Sections)}.");
        }
        return [.. ComponentMarkdown.Sections.Where(wanted.Contains)];
    }

    private string Line(BundleComponent c) => $"- **{c.Name}** (`{c.Slug}`, {c.Group}): {c.Description}{(c.InstallCommand() is { } install ? $" Package {c.Package}: `{install}`." : "")} {ComponentMarkdown.Link(c, docs.SiteUrl)}\n";
}
