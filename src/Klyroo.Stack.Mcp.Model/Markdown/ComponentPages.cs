using System.Text;
using System.Text.RegularExpressions;
using Klyroo.Stack.Mcp.Model;

namespace Klyroo.Stack.Mcp.Markdown;

/// <summary>
/// The component pages of the Klyroo.UI documentation site (<c>https://ui.klyroo.xyz/components/</c>): one Markdown file per component with its examples
/// and everything it accepts, an index page, and the navigation entries that list them by family. They are written into the <c>docs/</c> folder of the
/// <c>klyroo-ui</c> repository by <c>build/Klyroo.Stack.DocsBundle</c>, from the same bundle as the MCP server, so the pages cannot teach a parameter that
/// does not exist. This file is also compiled into the generator, so it depends on the bundle model only.
/// </summary>
public static class ComponentPages
{
    /// <summary>The folder of the pages below <c>docs/</c> of the <c>klyroo-ui</c> repository.</summary>
    public const string Folder = "components";

    /// <summary>The index page, <c>docs/components.md</c>.</summary>
    public const string IndexFile = "components.md";

    /// <summary>The line in <c>docs/site.yml</c> after which the generated navigation starts. What lies between the two markers is rewritten.</summary>
    public const string NavBegin = "# BEGIN generated components navigation";

    /// <summary>The line in <c>docs/site.yml</c> where the generated navigation ends.</summary>
    public const string NavEnd = "# END generated components navigation";

    /// <summary>The libraries that have component pages: the subdomain of their documentation site, the package their components come from (null: Klyroo.UI itself) and their name.</summary>
    public static readonly IReadOnlyList<(string Site, string? Package, string Name)> Libraries =
    [
        ("ui", null, "Klyroo.UI"), ("table", "Klyroo.Table", "Klyroo.Table"), ("form", "Klyroo.Form", "Klyroo.Form"),
        ("dashboard", "Klyroo.Dashboard", "Klyroo.Dashboard"), ("display", "Klyroo.Display", "Klyroo.Display"), ("spreadsheet", "Klyroo.Spreadsheet", "Klyroo.Spreadsheet"),
        ("charts", "Klyroo.Charts", "Klyroo.Charts"),
        ("guides", "Klyroo.Guides", "Klyroo.Guides"),
        ("agent", "Klyroo.Agent.Chat", "Klyroo.Agent"),
    ];

    /// <summary>
    /// The page <c>docs/components.md</c> of the hub site (klyroo-stack): every component of every library as a card that opens its page on the site of its library,
    /// so <c>klyroo.xyz/components/</c> exists and the examples are one click away. Each family is a section, named after its library when the library has several.
    /// </summary>
    public static string HubIndex(DocsBundle bundle)
    {
        var sb = new StringBuilder();
        var total = Libraries.Sum(l => Documented(bundle, l.Package).Count);
        sb.Append($"# Components\n\n{total} components in {Libraries.Count} libraries. A card opens the page of the component on the site of its library, with the live examples above their code, then its parameters, events and slots. ");
        sb.Append($"Each library also has its own index: {string.Join(", ", Libraries.Select(l => $"[{l.Name}](https://{l.Site}.klyroo.xyz/components/)"))}.\n");
        foreach (var (site, package, name) in Libraries)
        {
            var families = Families(bundle, package);
            foreach (var (title, components) in families)
            {
                sb.Append($"\n## {(families.Count > 1 ? $"{name}: {title}" : name)}\n\n");
                foreach (var component in components) sb.Append($"- [{component.Name}](https://{site}.klyroo.xyz/{Folder}/{component.Slug}/)\\\n  {Summary(component.Description)}\n");
            }
        }
        return sb.ToString();
    }

    /// <summary>The components of one library: the ones of the package <paramref name="package"/> (null for Klyroo.UI itself), since each library has a site of its own.</summary>
    public static IReadOnlyList<BundleComponent> Documented(DocsBundle bundle, string? package) => [.. bundle.Components.Where(c => c.Package == package)];

    /// <summary>The families of a library in the order of the bundle, each with its components. A library with a single family calls it "All components".</summary>
    private static IReadOnlyList<(string Title, IReadOnlyList<BundleComponent> Components)> Families(DocsBundle bundle, string? package)
    {
        var components = Documented(bundle, package);
        var groups = bundle.Groups.Where(g => components.Any(c => c.Group == g)).ToList();
        return [.. groups.Select(g => (groups.Count == 1 ? "All components" : g, (IReadOnlyList<BundleComponent>)[.. components.Where(c => c.Group == g)]))];
    }

    /// <summary>The pages by path below <c>docs/</c> (<c>components/button.md</c>, <c>components.md</c>).</summary>
    public static IReadOnlyDictionary<string, string> Render(DocsBundle bundle, string? package)
    {
        var pages = new SortedDictionary<string, string>(StringComparer.Ordinal) { [IndexFile] = Index(bundle, package) };
        foreach (var component in Documented(bundle, package)) pages[$"{Folder}/{component.Slug}.md"] = Page(component);
        return pages;
    }

    /// <summary>The <c>nav</c> entries of the families, one group each, to place in the <c>nav</c> list of <c>docs/site.yml</c> (indented by two spaces).</summary>
    public static string Navigation(DocsBundle bundle, string? package)
    {
        var sb = new StringBuilder();
        foreach (var (title, components) in Families(bundle, package))
        {
            sb.Append($"  - group: {title}\n    pages:\n");
            foreach (var component in components) sb.Append($"      - {Folder}/{component.Slug}\n");
        }
        return sb.ToString();
    }

    private static string Index(DocsBundle bundle, string? package)
    {
        var families = Families(bundle, package);
        var count = families.Sum(f => f.Components.Count);
        var sb = new StringBuilder();
        sb.Append("# Components\n\n");
        sb.Append($"{count} {(count == 1 ? "page" : "pages")}{(families.Count > 1 ? $" in {families.Count} families" : "")}{(count == 1 ? " with" : ", each with")} the live examples above their code, then the parameters, events and slots of its components. ");
        sb.Append("The [API reference](api-reference.md) lists every public type.\n");
        foreach (var (title, components) in families)
        {
            sb.Append($"\n## {title}\n\n");
            foreach (var component in components) sb.Append($"- [{component.Name}]({Folder}/{component.Slug}.md)\\\n  {Summary(component.Description)}\n");
        }
        return sb.ToString();
    }

    /// <summary>The first sentence of a description, for a card: the page has the rest.</summary>
    private static string Summary(string description)
    {
        var text = Plain(description);
        var end = text.IndexOf(". ", StringComparison.Ordinal);
        return end > 0 ? text[..(end + 1)] : text;
    }

    private static string Page(BundleComponent component)
    {
        var sb = new StringBuilder();
        sb.Append($"# {component.Name}\n\n");
        sb.Append($"{Plain(component.Description)}\n");

        if (component.Examples.Count > 0)
        {
            sb.Append("\n## Examples\n");
            foreach (var example in component.Examples)
            {
                sb.Append($"\n### {example.Title}\n\n");
                if (!string.IsNullOrWhiteSpace(example.Description)) sb.Append($"{Plain(example.Description)}\n\n");
                sb.Append(Fence(example.Source, "razor", $"demo=\"{example.Id}\""));
            }
        }

        if (component.Api.Count > 0)
        {
            sb.Append("\n## API\n");
            foreach (var api in component.Api) Api(sb, api);
        }
        return sb.ToString();
    }

    private static void Api(StringBuilder sb, BundleApiType api)
    {
        sb.Append($"\n### `{api.Name}`\n\n");
        if (!string.IsNullOrWhiteSpace(api.Summary)) sb.Append($"{Plain(api.Summary)}\n");

        Parameters(sb, "Parameters", api.Parameters, bindableHint: true);
        Parameters(sb, "Events", api.Events, bindableHint: false);
        Parameters(sb, "Slots", api.Slots, bindableHint: false);

        if (api.Ui is { Slots.Count: > 0 } ui)
        {
            sb.Append($"\n#### Ui slots\n\n`Ui` takes a `{ui.Type}` with one class string per slot, merged after the theme.{GroupHint(ui)}\n\n");
            sb.Append("| Slot | Styles |\n| :--- | :--- |\n");
            foreach (var slot in ui.Slots) sb.Append($"| `{slot.Name}` | {Cell(slot.Description)} |\n");
        }
    }

    /// <summary>How to write a slot that is in a group, for an override record that has groups.</summary>
    private static string GroupHint(BundleUi ui)
    {
        if (ui.Slots.FirstOrDefault(s => s.Name.Contains('.'))?.Name.Split('.') is not [var group, var slot]) return "";
        return $" A name with a dot is a slot of a group: `new {ui.Type} {{ {group} = new() {{ {slot} = \"...\" }} }}`.";
    }

    private static void Parameters(StringBuilder sb, string title, IReadOnlyList<BundleParameter> parameters, bool bindableHint)
    {
        if (parameters.Count == 0) return;
        var showDefault = parameters.Any(p => p.Default is not null);
        sb.Append($"\n#### {title}\n\n");
        sb.Append(showDefault ? "| Name | Type | Default | Description |\n| :--- | :--- | :--- | :--- |\n" : "| Name | Type | Description |\n| :--- | :--- | :--- |\n");
        foreach (var p in parameters)
        {
            var name = $"`{p.Name}`" + (p.Required ? " (required)" : "") + (bindableHint && p.Bindable ? $" (`@bind-{p.Name}`)" : "");
            var description = Cell(p.Description);
            if (p.Values is { Count: > 0 }) description += (description.Length > 0 ? " " : "") + "Values: " + string.Join(", ", p.Values.Select(v => $"`{v}`")) + ".";
            sb.Append(showDefault
                ? $"| {name} | `{p.Type}` | {(p.Default is null ? "" : $"`{Escape(p.Default)}`")} | {description} |\n"
                : $"| {name} | `{p.Type}` | {description} |\n");
        }
    }

    /// <summary>A code fence long enough that no line of the source can close it.</summary>
    private static string Fence(string source, string language, string info)
    {
        var longest = Regex.Matches(source, "`+").Select(m => m.Length).DefaultIfEmpty(0).Max();
        var fence = new string('`', Math.Max(3, longest + 1));
        return $"{fence}{language} {info}\n{source.Replace("\r\n", "\n").TrimEnd()}\n{fence}\n";
    }

    private static string Cell(string? text) => text is null ? "" : Escape(Plain(text));

    private static string Escape(string text) => text.Replace("|", "\\|");

    /// <summary>One line of text outside a code span: the descriptions of the catalog never need a line break, and a generic type name (<c>KlyTable&lt;TItem&gt;</c>) must not read as an HTML tag.</summary>
    private static string Plain(string? text) => text is null ? "" : Regex.Replace(text.Trim(), @"\s+", " ").Replace("<", "&lt;");
}
