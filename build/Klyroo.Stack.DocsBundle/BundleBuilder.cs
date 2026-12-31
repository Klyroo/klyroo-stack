using System.Reflection;
using System.Text.RegularExpressions;
using Klyroo.Stack.Mcp.Model;
using Klyroo.Stack.Site.Client.Docs;
using Klyroo.UI;
using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Stack.BundleGenerator;

/// <summary>
/// Builds the <see cref="DocsBundle"/> from what the docs site already knows: the catalog, <see cref="ApiReader"/> (parameters,
/// defaults and XML documentation), the embedded example sources and the guide pages.
/// </summary>
public static class BundleBuilder
{
    /// <param name="repoRoot">The repository folder.</param>
    /// <param name="extensions">The options classes of sister packages (see <c>KlyrooOptions.Extension</c>) whose themes the bundle also lists. Core only when null.</param>
    public static Klyroo.Stack.Mcp.Model.DocsBundle Build(string repoRoot, IEnumerable<Type>? extensions = null)
    {
        var options = new KlyrooOptions();
        var themes = ThemesOf(options, extensions);

        var components = Catalog.Components
            .Select(c => new BundleComponent(
                c.Slug, c.Name, c.Group, c.Description,
                [.. c.Examples.Select(Example)],
                [.. c.Api.Select(t => ApiType(t, themes, repoRoot))],
                PackageOf(c)))
            .ToList();

        return new Klyroo.Stack.Mcp.Model.DocsBundle(
            "Klyroo.UI",
            Version(),
            [.. Catalog.Groups.Where(g => components.Any(c => c.Group == g))],
            components,
            Guides(repoRoot),
            Icons(repoRoot))
        {
            LibraryDocs = LibraryGuides(repoRoot),
        };
    }

    /// <summary>The NuGet package of a component when it is not Klyroo.UI: the assembly of its first type from a sister package (<c>Klyroo.Table</c>).</summary>
    private static string? PackageOf(ComponentDoc component) =>
        component.Api.Select(t => t.Assembly.GetName().Name).FirstOrDefault(name => name is not ("Klyroo.UI" or "Klyroo.UI.Tokens"));

    private static string Version()
    {
        var info = typeof(KlyButton).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(KlyButton).Assembly.GetName().Version?.ToString() ?? "0.0.0";
        var plus = info.IndexOf('+');
        return plus < 0 ? info : info[..plus];
    }

    private static BundleExample Example(ExampleEntry entry)
    {
        using var stream = typeof(Catalog).Assembly.GetManifestResourceStream($"example:{entry.Type.Name}")
            ?? throw new InvalidOperationException($"The source of example {entry.Type.Name} is not embedded in the docs site.");
        var source = new StreamReader(stream).ReadToEnd().Replace("\r\n", "\n").TrimEnd();
        return new BundleExample(entry.Type.Name, entry.Title, entry.Description, source);
    }

    private static BundleApiType ApiType(Type type, IReadOnlyList<ThemeEntry> themes, string repoRoot)
    {
        var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
        var all = ApiReader.Parameters(type);
        var parameters = new List<BundleParameter>();
        var events = new List<BundleParameter>();
        var slots = new List<BundleParameter>();

        foreach (var p in all)
        {
            var property = definition.GetProperty(p.Name, BindingFlags.Public | BindingFlags.Instance)!;
            var typeName = ApiReader.TypeName(property.PropertyType);
            var bindable = definition.GetProperty(p.Name + "Changed", BindingFlags.Public | BindingFlags.Instance)?.PropertyType.Name.StartsWith("EventCallback", StringComparison.Ordinal) == true;
            var entry = new BundleParameter(
                p.Name, typeName, p.Default, p.Description,
                property.GetCustomAttribute<EditorRequiredAttribute>() is not null,
                bindable,
                ValuesOf(property.PropertyType));

            if (property.PropertyType.Name.StartsWith("EventCallback", StringComparison.Ordinal))
            {
                // XChanged is the other half of @bind-X, already shown as "bindable" on X.
                if (p.Name.EndsWith("Changed", StringComparison.Ordinal)
                    && definition.GetProperty(p.Name[..^"Changed".Length], BindingFlags.Public | BindingFlags.Instance) is not null)
                {
                    continue;
                }
                events.Add(entry);
            }
            else if (property.PropertyType.Name.StartsWith("RenderFragment", StringComparison.Ordinal))
            {
                slots.Add(entry);
            }
            else
            {
                parameters.Add(entry);
            }
        }

        return new BundleApiType(
            DisplayName(type), ApiReader.Describe(definition), parameters, events, slots,
            UiOf(definition), ThemeOf(definition, themes, repoRoot));
    }

    /// <summary><c>KlyTable&lt;TItem&gt;</c> for a generic component, its type name otherwise.</summary>
    private static string DisplayName(Type type)
    {
        if (!type.IsGenericType) return type.Name;
        var definition = type.GetGenericTypeDefinition();
        return $"{definition.Name[..definition.Name.IndexOf('`')]}<{string.Join(", ", definition.GetGenericArguments().Select(a => a.Name))}>";
    }

    private static IReadOnlyList<string>? ValuesOf(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum) return Enum.GetNames(type);
        if (type == typeof(KlyColor))
        {
            return [.. typeof(KlyColor).GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(p => p.PropertyType == typeof(KlyColor)).Select(p => ((KlyColor)p.GetValue(null)!).Value)];
        }
        return null;
    }

    private static BundleUi? UiOf(Type component)
    {
        var ui = component.GetProperty("Ui", BindingFlags.Public | BindingFlags.Instance);
        if (ui is null) return null;
        var uiType = Nullable.GetUnderlyingType(ui.PropertyType) ?? ui.PropertyType;
        var slots = SlotsOf(uiType).ToList();
        return new BundleUi(ApiReader.TypeName(uiType), slots);
    }

    /// <summary>The slots of an override record. A record that groups its slots by area (DataListUi) gives <c>Toolbar.ResultCount</c> for the ones of a group.</summary>
    private static IEnumerable<BundleUiSlot> SlotsOf(Type uiType, string prefix = "")
    {
        foreach (var property in uiType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (property.PropertyType == typeof(string)) yield return new BundleUiSlot(prefix + property.Name, ApiReader.Describe(property));
            else if (prefix.Length == 0 && property.PropertyType.Name.EndsWith("Ui", StringComparison.Ordinal))
            {
                foreach (var slot in SlotsOf(property.PropertyType, property.Name + ".")) yield return slot;
            }
        }
    }

    private static BundleTheme? ThemeOf(Type component, IReadOnlyList<ThemeEntry> themes, string repoRoot)
    {
        var name = component.Name.StartsWith("Kly", StringComparison.Ordinal) ? component.Name[3..] : component.Name;
        if (name.Contains('`')) name = name[..name.IndexOf('`')];

        // A component of a sister package sees its own extension themes first, and a core theme of the same name never wins over them.
        var fromExtension = component.Assembly != typeof(KlyButton).Assembly;
        var candidates = (fromExtension ? themes.OrderBy(t => t.Owner is null) : themes.Where(t => t.Owner is null)).ToList();

        // The component says which theme it resolves: the first "Options.X", "Options.Extension<T>().X" or "<Prefix>Options.X" (a property of the options of a sister package, like
        // ToolsOptions.X) of its source that names a theme. A prefix means the theme is one of an extension.
        var match = SourceFiles(repoRoot, component)
            .SelectMany(file => OptionsAccess.Matches(File.ReadAllText(file)).Select(m => (Property: m.Groups["p"].Value, Owner: m.Groups["t"].Success ? m.Groups["t"].Value : null, Prefixed: m.Groups["o"].Length > 0)))
            .Select(a => a.Owner is not null
                ? candidates.FirstOrDefault(t => t.Owner is not null && t.Property == a.Property && OwnerMatches(t.Owner, a.Owner))
                : a.Prefixed
                    ? candidates.FirstOrDefault(t => t.Owner is not null && t.Property == a.Property)
                    : candidates.FirstOrDefault(t => t.Owner is null && t.Property == a.Property))
            .FirstOrDefault(t => t is not null);
        match ??= candidates.FirstOrDefault(t => string.Equals(t.Property, name, StringComparison.OrdinalIgnoreCase));
        if (match is null) return null;

        var theme = match.Theme;
        return new BundleTheme(
            theme.Name,
            match.Property,
            theme.Slots.ToDictionary(s => s.Key, s => s.Value),
            theme.Variants.ToDictionary(
                v => v.Key,
                v => (IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>)v.Value.ToDictionary(
                    value => value.Key,
                    value => (IReadOnlyDictionary<string, string>)value.Value.ToDictionary(s => s.Key, s => s.Value))),
            theme.DefaultVariants.ToDictionary(d => d.Key, d => d.Value),
            [.. theme.CompoundVariants.Select(c => new BundleCompound(
                c.When.ToDictionary(w => w.Key, w => w.Value),
                c.Classes.ToDictionary(s => s.Key, s => s.Value)))]);
    }

    /// <summary>The sources of a component: <c>src/&lt;its assembly&gt;/Components/&lt;Name&gt;.razor*</c>.</summary>
    private static IEnumerable<string> SourceFiles(string repoRoot, Type component)
    {
        var name = component.Name.Contains('`') ? component.Name[..component.Name.IndexOf('`')] : component.Name;
        var asm = component.Assembly.GetName().Name!;
        var candidates = new[]
        {
            Path.Combine(repoRoot, "src", asm, "Components"),
            Path.Combine(repoRoot, "..", "klyroo-ui", "src", asm, "Components"),
            Path.Combine(repoRoot, "..", "klyroo-table", "src", asm, "Components"),
        };
        foreach (var directory in candidates)
        {
            if (Directory.Exists(directory))
                return Directory.EnumerateFiles(directory, name + ".razor*", SearchOption.AllDirectories);
        }
        return [];
    }

    /// <summary><c>Options.Button</c> (core), <c>Options.Extension&lt;ToolsOptions&gt;().DataList</c> or <c>ToolsOptions.DataList</c> (a sister package).</summary>
    private static readonly Regex OptionsAccess = new(@"\b(?<o>\w*)Options\.(?:Extension<(?<t>[\w.]+)>\(\)\.)?(?<p>\w+)", RegexOptions.Compiled);

    private static bool OwnerMatches(Type owner, string written) =>
        written == owner.Name || written == owner.FullName || written.EndsWith("." + owner.Name, StringComparison.Ordinal);

    /// <summary>A theme of an options object: <see cref="Owner"/> is the extension options class, null for core.</summary>
    private sealed record ThemeEntry(string Property, ComponentTheme Theme, Type? Owner);

    private static List<ThemeEntry> ThemesOf(KlyrooOptions options, IEnumerable<Type>? extensions)
    {
        // Only this build-time generator needs property names. Runtime theme discovery stays reflection-free.
        static IEnumerable<ThemeEntry> Read(object instance, Type? owner)
        {
            foreach (var property in instance.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (property.PropertyType == typeof(ComponentTheme) && property.GetValue(instance) is ComponentTheme theme)
                    yield return new ThemeEntry(property.Name, theme, owner);
            }
        }

        var themes = Read(options, null).ToList();
        foreach (var extension in extensions ?? [])
        {
            var instance = Activator.CreateInstance(extension) ?? throw new InvalidOperationException($"Cannot create {extension}.");
            themes.AddRange(Read(instance, extension));
        }
        return themes;
    }

    /// <summary>The theme the bundle describes for a component: used by <see cref="Build"/>, exposed so a sister package can check its own components.</summary>
    public static BundleTheme? ThemeFor(Type component, string repoRoot, IEnumerable<Type>? extensions = null) =>
        ThemeOf(component, ThemesOf(new KlyrooOptions(), extensions), repoRoot);

    private static IReadOnlyList<string> Icons(string repoRoot)
    {
        // The Lucide icons embedded in the library; the class is internal, so it is read by reflection.
        var registry = typeof(KlyButton).Assembly.GetType("Klyroo.UI.BuiltinIcons");
        var builtin = registry?.GetField("Lucide", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IReadOnlyDictionary<string, string>;
        // Plus the ones of the sister packages: their registrars add them at startup, so the list they are generated from is read (build/tools-icons.json).
        var tools = Path.Combine(repoRoot, "..", "klyroo-ui", "build", "tools-icons.json");
        var fromTools = File.Exists(tools)
            ? System.Text.Json.JsonDocument.Parse(File.ReadAllText(tools)).RootElement.GetProperty("icons").EnumerateArray().Select(e => e.GetString()!)
            : [];
        return [.. (builtin?.Keys ?? []).Union(fromTools, StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }

    private static IReadOnlyList<BundleGuide> Guides(string repoRoot)
    {
        var pagesDirectory = Path.Combine(repoRoot, "site", "Klyroo.Stack.Site.Client", "Pages", "Docs");
        var routes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(pagesDirectory, "*.razor"))
        {
            var text = File.ReadAllText(file);
            foreach (Match m in Regex.Matches(text, """^@page\s+"([^"]+)"\s*$""", RegexOptions.Multiline))
            {
                routes[m.Groups[1].Value] = file;
            }
        }

        var guides = new List<BundleGuide>();
        foreach (var (href, title, section) in Catalog.Guides)
        {
            if (!routes.TryGetValue(href, out var file))
            {
                throw new InvalidOperationException($"Catalog.Guides lists {href}, but no page in {pagesDirectory} declares that route.");
            }
            var markdown = GuideMarkdown.Convert(File.ReadAllText(file), new Dictionary<string, string>
            {
                ["Klyroo.Stack.Site.Client.Docs.Catalog.Components.Length"] = Catalog.Components.Length.ToString(),
            });
            guides.Add(new BundleGuide(href, title, section, markdown));
        }
        return guides;
    }

    // The documentation pages of every library repository cloned next to this one, so the MCP server answers about
    // Klyroo.Form, Charts, Dashboard, Display, Spreadsheet, Guides, Query, DB and Agent too. A repository that is not cloned is skipped.
    private static readonly (string File, string Title)[] LibraryPages =
    [
        ("getting-started.md", "Getting started"),
        ("guides.md", "Guides"),
        ("concepts.md", "Concepts"),
        ("platforms.md", "Platforms"),
        ("faq.md", "FAQ"),
        ("api-reference.md", "API reference"),
    ];

    // The documentation of this repository (the hub): the templates and the getting started live in guides.md and getting-started.md. They are served under
    // /stack/docs/, and benchmarks.md comes with them. README.md is the index of the folder, not a page.
    private static readonly (string File, string Title)[] StackPages = [.. LibraryPages, ("benchmarks.md", "Benchmarks")];

    private static IReadOnlyList<BundleGuide> LibraryGuides(string repoRoot)
    {
        var guides = new List<BundleGuide>();
        var parent = Path.GetFullPath(Path.Combine(repoRoot, ".."));
        foreach (var module in Klyroo.Stack.KlyrooStackCatalog.Modules)
        {
            // Klyroo.UI and the Table components are documented component by component already.
            if (module.Id is "klyroo-ui") continue;
            var docs = Path.Combine(parent, module.RepositoryPath, "docs");
            if (!Directory.Exists(docs)) continue;
            var slug = module.RepositoryPath.StartsWith("klyroo-", StringComparison.Ordinal) ? module.RepositoryPath["klyroo-".Length..] : module.RepositoryPath;
            foreach (var (file, title) in LibraryPages)
            {
                var path = Path.Combine(docs, file);
                if (!File.Exists(path)) continue;
                var markdown = File.ReadAllText(path).Replace("\r\n", "\n").TrimEnd();
                guides.Add(new BundleGuide($"/{slug}/docs/{Path.GetFileNameWithoutExtension(file)}", $"{module.Name}: {title}", module.Name, markdown));
            }
        }
        guides.AddRange(StackGuides(repoRoot));
        return guides;
    }

    private static IEnumerable<BundleGuide> StackGuides(string repoRoot)
    {
        foreach (var (file, title) in StackPages)
        {
            var path = Path.Combine(repoRoot, "docs", file);
            if (!File.Exists(path)) continue;
            var markdown = File.ReadAllText(path).Replace("\r\n", "\n").TrimEnd();
            yield return new BundleGuide($"/stack/docs/{Path.GetFileNameWithoutExtension(file)}", $"Klyroo.Stack: {title}", "Klyroo.Stack", markdown);
        }
    }
}
