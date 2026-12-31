using System.Text.Json;
using ModelContextProtocol;

namespace Klyroo.Stack.Mcp.Tests;

/// <summary>The tool methods are called directly: the protocol layer is covered by ServerTests.</summary>
public class ToolsTests
{
    private static DocsTools Tools => TestSupport.Tools;

    private static string FirstResultName(string output)
    {
        var line = output.Split('\n').First(l => l.StartsWith("- **", StringComparison.Ordinal));
        return line["- **".Length..line.IndexOf("**", 4, StringComparison.Ordinal)];
    }

    [Fact]
    public void The_server_exposes_the_documented_tools()
    {
        string[] expected =
            ["search-components", "get-component", "get-component-metadata", "list-examples", "get-example",
             "search-documentation", "get-documentation-page", "search-icons", "get-installation-guide", "resolve-module"];
        Assert.Equal(expected.Order(), DocsTools.Names.Order());
    }

    // ---- search-components ----

    [Theory]
    [InlineData("button", "Button")]
    [InlineData("Button", "Button")]
    [InlineData("KlyButton", "Button")]
    [InlineData("dropdown menu", "DropdownMenu")]
    [InlineData("dropdown-menu", "DropdownMenu")]
    [InlineData("tabs", "Tabs")]
    [InlineData("modal", "Modal")]
    [InlineData("input", "Input")]
    [InlineData("select", "Select")]
    [InlineData("chat message", "ChatMessage")]
    public void Search_ranks_the_exact_name_first(string query, string expected)
    {
        Assert.Equal(expected, FirstResultName(Tools.SearchComponents(query)));
    }

    [Theory]
    [InlineData("dialog", "Modal")]
    [InlineData("popup window", "Modal")]
    [InlineData("snackbar", "Toast")]
    [InlineData("notifications", "Toast")]
    [InlineData("date picker", "InputDate")]
    [InlineData("autocomplete", "InputMenu")]
    [InlineData("otp code", "PinInput")]
    [InlineData("drag and drop upload", "FileUpload")]
    [InlineData("login form", "AuthForm")]
    [InlineData("star rating", "InputRating")]
    [InlineData("wizard", "Stepper")]
    [InlineData("rich text editor", "Editor")]
    [InlineData("breadcrumbs", "Breadcrumb")]
    public void Search_finds_alternate_names_and_intents(string query, string expected)
    {
        Assert.Equal(expected, FirstResultName(Tools.SearchComponents(query)));
    }

    [Fact]
    public void An_exact_name_beats_components_that_merely_contain_it()
    {
        // "Page" also appears in PageHero, PageHeader... but the Page component comes first.
        Assert.Equal("Page", FirstResultName(Tools.SearchComponents("page")));
        // Input is a prefix of InputDate, InputMenu...
        var names = Tools.SearchComponents("input", limit: 6).Split('\n').Where(l => l.StartsWith("- **")).ToList();
        Assert.StartsWith("- **Input**", names[0]);
        Assert.All(names.Skip(1), n => Assert.Contains("Input", n));
    }

    [Fact]
    public void Search_without_a_query_lists_every_component_by_family()
    {
        var output = Tools.SearchComponents();

        Assert.Contains($"{TestSupport.Bundle.Components.Count} components", output);
        foreach (var group in TestSupport.Bundle.Groups) Assert.Contains($"## {group}", output);
        foreach (var component in TestSupport.Bundle.Components) Assert.Contains($"`{component.Slug}`", output);
    }

    [Fact]
    public void Search_can_be_restricted_to_a_family_and_limited()
    {
        var overlays = Tools.SearchComponents(group: "overlay");
        Assert.Contains("**Modal**", overlays);
        Assert.DoesNotContain("**Button**", overlays);

        var limited = Tools.SearchComponents("input", limit: 3);
        Assert.Equal(3, limited.Split('\n').Count(l => l.StartsWith("- **")));
    }

    [Fact]
    public void Search_rejects_an_unknown_family_and_reports_no_match()
    {
        var error = Assert.Throws<McpException>(() => Tools.SearchComponents(group: "Widgets"));
        Assert.Contains("Elements", error.Message);

        Assert.Contains("No component matches", Tools.SearchComponents("zzzzqqqq"));
    }

    [Fact]
    public void Every_alternate_name_points_at_a_component_that_exists()
    {
        var slugs = TestSupport.Bundle.Components.Select(c => c.Slug).ToHashSet();
        foreach (var (alias, targets) in DocsService.Aliases)
        {
            Assert.All(targets, slug => Assert.True(slugs.Contains(slug), $"alias '{alias}' points to unknown slug '{slug}'"));
        }
    }

    // ---- get-component ----

    [Fact]
    public void Get_component_returns_usage_examples_and_api_by_default()
    {
        var output = Tools.GetComponent("button");

        Assert.StartsWith("# Button", output);
        Assert.Contains("## Usage", output);
        Assert.Contains("## Examples", output);
        Assert.Contains("## API", output);
        Assert.DoesNotContain("## Theme", output);
        Assert.Contains("`Variant`: `KlyButtonVariant` = `KlyButtonVariant.Solid`", output);
        Assert.Contains("<KlyButton", output);
        Assert.Contains("/components/button", output);
    }

    [Fact]
    public void Get_component_returns_only_the_sections_asked_for()
    {
        var api = Tools.GetComponent("Button", "api");
        Assert.Contains("## API", api);
        Assert.DoesNotContain("## Usage", api);
        Assert.DoesNotContain("## Examples", api);

        var theme = Tools.GetComponent("button", "theme");
        Assert.Contains("## Theme", theme);
        Assert.Contains("o.Button", theme);
        Assert.Contains("`solid` on `base`", theme);
        Assert.DoesNotContain("## API", theme);

        var two = Tools.GetComponent("button", "theme, usage");
        Assert.True(two.IndexOf("## Usage", StringComparison.Ordinal) < two.IndexOf("## Theme", StringComparison.Ordinal));
    }

    [Fact]
    public void Get_component_accepts_the_name_slug_or_type_of_a_component()
    {
        var expected = Tools.GetComponent("dropdown-menu", "usage");
        Assert.Equal(expected, Tools.GetComponent("DropdownMenu", "usage"));
        Assert.Equal(expected, Tools.GetComponent("KlyDropdownMenu", "usage"));
        Assert.Equal(expected, Tools.GetComponent("dropdown_menu", "usage"));
    }

    [Fact]
    public void Get_component_with_an_unknown_name_lists_close_matches()
    {
        var error = Assert.Throws<McpException>(() => Tools.GetComponent("Buton"));
        Assert.Contains("No component named 'Buton'", error.Message);
        Assert.Contains("Button", error.Message);

        var menu = Assert.Throws<McpException>(() => Tools.GetComponent("dropdown"));
        Assert.Contains("DropdownMenu", menu.Message);

        var intent = Assert.Throws<McpException>(() => Tools.GetComponent("date picker"));
        Assert.Contains("InputDate", intent.Message);
    }

    [Fact]
    public void Get_component_rejects_an_unknown_section()
    {
        var error = Assert.Throws<McpException>(() => Tools.GetComponent("button", "api,changelog"));
        Assert.Contains("changelog", error.Message);
        Assert.Contains("usage, examples, api, theme", error.Message);
    }

    [Fact]
    public void A_component_without_a_theme_says_so()
    {
        Assert.Contains("no theme of its own", Tools.GetComponent("theme", "theme"));
    }

    // ---- get-component-metadata ----

    [Fact]
    public void Metadata_is_compact_json_by_default()
    {
        using var doc = JsonDocument.Parse(Tools.GetComponentMetadata("button"));
        var type = doc.RootElement.GetProperty("components")[0];

        Assert.Equal("KlyButton", type.GetProperty("type").GetString());
        var parameters = type.GetProperty("parameters").EnumerateArray().Select(p => p.GetString()).ToList();
        Assert.Contains("Variant: KlyButtonVariant = KlyButtonVariant.Solid", parameters);
        Assert.Contains("OnClick: EventCallback<MouseEventArgs>", type.GetProperty("events").EnumerateArray().Select(p => p.GetString()));
        Assert.Contains("ChildContent", type.GetProperty("slots").EnumerateArray().Select(p => p.GetString()));
        Assert.Contains("Base", type.GetProperty("ui").GetProperty("slots").EnumerateArray().Select(p => p.GetString()));
        Assert.False(type.TryGetProperty("theme", out _));
        Assert.False(type.TryGetProperty("summary", out _));
    }

    [Fact]
    public void Full_metadata_has_descriptions_values_and_theme()
    {
        using var doc = JsonDocument.Parse(Tools.GetComponentMetadata("button", full: true));
        var type = doc.RootElement.GetProperty("components")[0];

        var variant = type.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "Variant");
        Assert.Equal("KlyButtonVariant", variant.GetProperty("type").GetString());
        Assert.Contains("Ghost", variant.GetProperty("values").EnumerateArray().Select(v => v.GetString()));
        Assert.Equal("Button", type.GetProperty("theme").GetProperty("property").GetString());
        Assert.True(type.GetProperty("summary").GetString()!.Length > 10);
    }

    [Fact]
    public void Metadata_of_an_unknown_component_fails_helpfully()
    {
        var error = Assert.Throws<McpException>(() => Tools.GetComponentMetadata("slidover"));
        Assert.Contains("Slideover", error.Message);
    }

    // ---- examples ----

    [Fact]
    public void List_examples_lists_all_or_those_of_one_component()
    {
        var all = Tools.ListExamples();
        Assert.Contains("ButtonVariantsExample", all);
        Assert.Contains("ModalNestedExample", all);

        var button = Tools.ListExamples("button");
        Assert.Contains("ButtonVariantsExample", button);
        Assert.DoesNotContain("ModalNestedExample", button);

        var nested = Tools.ListExamples(query: "nested");
        Assert.Contains("ModalNestedExample", nested);
        Assert.DoesNotContain("ButtonVariantsExample", nested);
    }

    [Fact]
    public void Get_example_returns_the_source_with_or_without_the_suffix()
    {
        var output = Tools.GetExample("ButtonVariantsExample");

        Assert.Contains("```razor", output);
        Assert.Contains("<KlyButton", output);
        Assert.Equal(output, Tools.GetExample("ButtonVariants"));
        Assert.Equal(output, Tools.GetExample("buttonvariants"));
    }

    [Fact]
    public void Get_example_with_an_unknown_name_suggests_close_ones()
    {
        var error = Assert.Throws<McpException>(() => Tools.GetExample("KlyButtonVariant"));
        Assert.Contains("ButtonVariantsExample", error.Message);

        var nothing = Assert.Throws<McpException>(() => Tools.GetExample("Qqqq"));
        Assert.Contains("list-examples", nothing.Message);
    }

    // ---- documentation ----

    [Fact]
    public void Search_documentation_finds_guides_and_components()
    {
        var theming = Tools.SearchDocumentation("global theme AddKlyrooUi");
        Assert.Contains("/docs/theming", theming);

        var render = Tools.SearchDocumentation("static rendering");
        Assert.Contains("/docs/render-modes", render);

        var components = Tools.SearchDocumentation("native modal dialog", "components");
        Assert.Contains("/components/modal", components);
        Assert.DoesNotContain("/docs/", components);

        var guides = Tools.SearchDocumentation("theme", "guides");
        Assert.Contains("/docs/theming", guides);
        Assert.DoesNotContain("/components/", guides);
    }

    [Fact]
    public void The_documentation_of_every_library_is_searchable_and_readable()
    {
        var hits = Tools.SearchDocumentation("RegisterForm AgentBridgeService", "guides");
        Assert.Contains("/agent/docs/", hits);

        var page = Tools.GetDocumentationPage("/form/docs/getting-started");
        Assert.Contains("FormSchema", page);

        foreach (var library in new[] { "query", "db", "table", "form", "charts", "dashboard", "display", "spreadsheet", "guides", "agent", "hotkey" })
        {
            Assert.Contains(TestSupport.Service.Bundle.LibraryDocs, g => g.Path == $"/{library}/docs/getting-started");
        }
    }

    [Fact]
    public void The_documentation_of_the_hub_carries_the_templates_and_is_searchable()
    {
        foreach (var page in new[] { "getting-started", "guides", "concepts", "platforms", "faq", "api-reference", "benchmarks" })
        {
            Assert.Contains(TestSupport.Service.Bundle.LibraryDocs, g => g.Path == $"/stack/docs/{page}");
        }

        var guide = Tools.GetDocumentationPage("/stack/docs/guides");
        Assert.Contains("Start a project from a template", guide);
        Assert.Contains("--interactivity", guide);

        var hits = Tools.SearchDocumentation("klyroo-saas interactivity product-name", "guides");
        Assert.Contains("/stack/docs/guides", hits);
    }

    // ---- resolve-module ----

    [Theory]
    [InlineData("KlyDataList", "Klyroo.Table", "klyroo-admin")]
    [InlineData("KlyDataList<Order>", "Klyroo.Table", "klyroo-admin")]
    [InlineData("DashboardController", "Klyroo.Dashboard", "klyroo-admin")]
    [InlineData("FormService", "Klyroo.Form", "klyroo-saas")]
    [InlineData("KlySpreadsheetImport", "Klyroo.Spreadsheet", "klyroo-admin")]
    [InlineData("GuideService", "Klyroo.Guides", "klyroo-saas")]
    [InlineData("AgentBridgeService", "Klyroo.Agent", "klyroo-headless")]
    [InlineData("klyroo-query", "Klyroo.Query", "klyroo-headless")]
    [InlineData("KlyLive", "Klyroo.DB", "klyroo-headless")]
    [InlineData("Klyroo.Form.Core", "Klyroo.Form", "klyroo-saas")]
    [InlineData("klyroo.display", "Klyroo.Display", "klyroo-saas")]
    public void Resolve_module_names_the_library_the_packages_and_the_template(string name, string library, string template)
    {
        var answer = Tools.ResolveModule(name);

        Assert.StartsWith($"# {library} (", answer);
        Assert.Contains($"dotnet add package {library} --prerelease", answer);
        Assert.Contains($"`{template}`", answer);
        Assert.Contains("SKILL.md", answer);
        Assert.Contains("AddKlyrooStack", answer);
    }

    [Fact]
    public void Resolve_module_does_not_offer_Klyroo_Stack_for_a_library_the_meta_package_leaves_out()
    {
        var answer = Tools.ResolveModule("HotkeyClient");

        Assert.StartsWith("# Klyroo.Hotkey (", answer);
        Assert.Contains("dotnet add package Klyroo.Hotkey --prerelease", answer);
        Assert.Contains("not part of `Klyroo.Stack`", answer);
        Assert.DoesNotContain("AddKlyrooStack", answer);
        // One package, named once: it is not a Blazor package and a headless one besides.
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(answer, "dotnet add package Klyroo.Hotkey "));
        Assert.DoesNotContain("Blazor:", answer);
    }

    [Fact]
    public void Resolve_module_says_that_AddKlyrooStack_leaves_the_registration_of_the_database_to_the_app()
    {
        Assert.Contains("services.AddKlyrooDB<AppDb>()", Tools.ResolveModule("LiveDb"));
        Assert.DoesNotContain("AddKlyrooDB", Tools.ResolveModule("KlyDataList"));
    }

    [Fact]
    public void Resolve_module_never_tells_to_install_a_package_that_is_not_published()
    {
        // The build tasks ship inside the Klyroo.UI package (IsPackable is false): there is no Klyroo.UI.Build.Tasks on NuGet. The tokens are a package of their own.
        var answer = Tools.ResolveModule("KlyButton");

        Assert.StartsWith("# Klyroo.UI (", answer);
        Assert.DoesNotContain("Build.Tasks", answer);
        Assert.Contains("Klyroo.UI.Tokens", answer);
    }

    [Fact]
    public void The_libraries_said_to_be_in_Klyroo_Stack_are_the_ones_its_project_references()
    {
        var project = File.ReadAllText(Path.Combine(TestSupport.RepoRoot, "src", "Klyroo.Stack", "Klyroo.Stack.csproj"));
        var referenced = System.Text.RegularExpressions.Regex.Matches(project, @"\\(klyroo-[a-z]+)\\src\\")
            .Select(m => m.Groups[1].Value)
            .ToHashSet();

        Assert.Equal(referenced.Order(), DocsTools.MetaPackageModules.Order());
        Assert.All(DocsTools.MetaPackageModules, id => Assert.NotNull(KlyrooStackCatalog.GetModule(id)));
    }

    [Theory]
    [InlineData("Klyroo.Form.DataAnnotations", "Klyroo.Form")]
    [InlineData("klyroo.ui.server", "Klyroo.UI")]
    [InlineData("Klyroo.Query.EntityFrameworkCore", "Klyroo.Query")]
    [InlineData("Klyroo.Agent.AI", "Klyroo.Agent")]
    [InlineData("Klyroo.Agent.Chat", "Klyroo.Agent")]
    public void Resolve_module_resolves_an_add_on_package_to_its_library_and_lists_it_to_install(string package, string library)
    {
        var answer = Tools.ResolveModule(package);
        var addOn = KlyrooStackCatalog.GetModule(package)!.AddOnPackages!.Single(p => string.Equals(p, package, StringComparison.OrdinalIgnoreCase));

        Assert.StartsWith($"# {library} (", answer);
        Assert.Contains($"dotnet add package {addOn} --prerelease", answer);
    }

    [Fact]
    public void Resolve_module_lists_every_add_on_package_of_a_library_in_its_packages_section()
    {
        foreach (var module in KlyrooStackCatalog.Modules.Where(m => m.AddOnPackages is { Count: > 0 }))
        {
            var answer = Tools.ResolveModule(module.Id);
            foreach (var addOn in module.AddOnPackages!)
            {
                Assert.Contains($"dotnet add package {addOn} --prerelease", answer);
            }
        }
    }

    [Fact]
    public void Resolve_module_agrees_with_the_catalog_for_every_main_type_of_every_library()
    {
        foreach (var module in KlyrooStackCatalog.Modules)
        {
            foreach (var type in module.KeyComponents)
            {
                var owner = KlyrooStackCatalog.ResolveComponentModule(type)!;
                Assert.StartsWith($"# {owner.Name} (`{owner.Id}`)", Tools.ResolveModule(type));
            }
        }
    }

    [Fact]
    public void Resolve_module_reaches_a_klyroo_ui_component_that_the_catalog_does_not_list_through_its_package()
    {
        var answer = Tools.ResolveModule("Header");

        Assert.StartsWith("# Klyroo.UI (", answer);
        Assert.Contains("component page of the docs", answer);
    }

    [Fact]
    public void Resolve_module_describes_a_template_by_the_libraries_it_shows()
    {
        var answer = Tools.ResolveModule("klyroo-admin");

        Assert.StartsWith("# Template `klyroo-admin`", answer);
        Assert.Contains("dotnet new klyroo-admin -n MyApp", answer);
        Assert.Contains("Klyroo.Table", answer);
        Assert.Contains("Klyroo.Spreadsheet", answer);
    }

    [Fact]
    public void Resolve_module_rejects_an_empty_or_unknown_name_and_lists_what_exists()
    {
        var empty = Assert.Throws<McpException>(() => Tools.ResolveModule(" "));
        Assert.Contains("Klyroo.Table (klyroo-table)", empty.Message);

        var unknown = Assert.Throws<McpException>(() => Tools.ResolveModule("NotAThing"));
        Assert.Contains("No library of the Klyroo ecosystem lists 'NotAThing'", unknown.Message);
        Assert.Contains("klyroo-saas", unknown.Message);
    }

    [Fact]
    public void Search_documentation_validates_the_section_and_reports_no_result()
    {
        Assert.Throws<McpException>(() => Tools.SearchDocumentation("x", "blog"));
        Assert.Contains("Nothing found", Tools.SearchDocumentation("zzzzqqqq"));
    }

    [Fact]
    public void Get_documentation_page_returns_a_guide_by_path()
    {
        var expected = Tools.GetDocumentationPage("/docs/theming");

        Assert.Contains("# Theming", expected);
        Assert.Contains("o.Button.Slot", expected);
        Assert.Equal(expected, Tools.GetDocumentationPage("docs/theming"));
        Assert.Equal(expected, Tools.GetDocumentationPage("theming"));
        Assert.Contains("# Introduction", Tools.GetDocumentationPage("/docs"));
    }

    [Fact]
    public void Get_documentation_page_can_filter_by_heading()
    {
        var output = Tools.GetDocumentationPage("/docs/theming", "global, per instance");

        Assert.Contains("## Global theme", output);
        Assert.Contains("## Per instance", output);
        Assert.DoesNotContain("## Design tokens", output);

        var error = Assert.Throws<McpException>(() => Tools.GetDocumentationPage("/docs/theming", "nothing like this"));
        Assert.Contains("Design tokens", error.Message);
    }

    [Fact]
    public void Get_documentation_page_serves_component_pages_and_explains_unknown_paths()
    {
        var page = Tools.GetDocumentationPage("/components/modal");
        Assert.Contains("# Modal", page);
        Assert.Contains("## API", page);

        var error = Assert.Throws<McpException>(() => Tools.GetDocumentationPage("/docs/nope"));
        Assert.Contains("/docs/installation", error.Message);

        Assert.Throws<McpException>(() => Tools.GetDocumentationPage("/components/nope"));
    }

    // ---- icons ----

    [Fact]
    public void Search_icons_finds_built_in_names()
    {
        Assert.Contains("- search", Tools.SearchIcons("search"));
        var chevrons = Tools.SearchIcons("chevron");
        Assert.Contains("- chevron-down", chevrons);
        Assert.Contains("- chevron-up", chevrons);
        var description = typeof(DocsTools).GetMethod(nameof(DocsTools.SearchIcons))!
            .GetCustomAttributes(typeof(System.ComponentModel.DescriptionAttribute), false).Cast<System.ComponentModel.DescriptionAttribute>().Single().Description;
        Assert.Contains("Iconify", description);
        Assert.Contains("No built-in icon", Tools.SearchIcons("zzzzqqqq"));
        Assert.Equal(5, Tools.SearchIcons(limit: 5).Split('\n').Count(l => l.StartsWith("- ")));
    }

    // ---- installation ----

    [Theory]
    [InlineData("auto", "precompiled")]
    [InlineData("auto", "tailwind")]
    [InlineData("server", "precompiled")]
    [InlineData("server", "tailwind")]
    [InlineData("wasm", "precompiled")]
    [InlineData("wasm", "tailwind")]
    [InlineData("ssr", "precompiled")]
    [InlineData("ssr", "tailwind")]
    public void Installation_guide_covers_every_render_mode_and_css_mode(string renderMode, string css)
    {
        var output = Tools.GetInstallationGuide(renderMode, css);

        Assert.Contains("dotnet add package Klyroo.UI", output);
        Assert.Contains("AddKlyrooUi", output);
        Assert.Contains("KlyColorModeScript", output);
        Assert.Equal(css == "tailwind", output.Contains("obj/klyroo/klyroo.theme.css"));
        Assert.Equal(css == "precompiled", output.Contains("_content/Klyroo.UI/klyroo.css"));
        Assert.Equal(renderMode is "auto" or "wasm", output.Contains("`.Client` project"));
    }

    [Fact]
    public void Installation_guide_defaults_to_auto_and_precompiled_and_rejects_unknown_modes()
    {
        Assert.Equal(Tools.GetInstallationGuide("auto", "precompiled"), Tools.GetInstallationGuide());
        Assert.Contains("Interactive Auto", Tools.GetInstallationGuide());

        Assert.Contains("auto, server, wasm, ssr", Assert.Throws<McpException>(() => Tools.GetInstallationGuide("blazor")).Message);
        Assert.Contains("precompiled, tailwind", Assert.Throws<McpException>(() => Tools.GetInstallationGuide(css: "sass")).Message);
    }

    [Fact]
    public void Installation_snippets_match_the_installation_guide_of_the_docs_site()
    {
        var guide = TestSupport.Bundle.Guides.Single(g => g.Path == "/docs/installation").Markdown;

        foreach (var line in InstallationGuide.StylesheetHead.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("<link") || l.StartsWith("<KlyColorModeScript")))
        {
            Assert.Contains(line, guide);
        }
        foreach (var line in InstallationGuide.TailwindImport.Split('\n')) Assert.Contains(line.Trim(), guide);
    }
}
