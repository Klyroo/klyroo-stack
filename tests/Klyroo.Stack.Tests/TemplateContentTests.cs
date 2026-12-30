using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace Klyroo.Stack.Tests;

/// <summary>
/// Checks of the template sources that need no <c>dotnet new</c>: what a template says about itself, and that the markup only uses classes a stylesheet it
/// loads actually defines. The apps load precompiled sheets, not a Tailwind build of their own markup, so a utility class that none of them holds does nothing.
/// </summary>
public sealed partial class TemplateContentTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Klyroo.Stack.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Klyroo.Stack.slnx was not found above the test output.");
    }

    private static string ContentDirectory => Path.Combine(Root, "templates", "Klyroo.Templates", "content");

    public static TheoryData<string> Templates() => new(Directory.GetDirectories(ContentDirectory).Select(d => Path.GetFileName(d)!).Order());

    [Theory]
    [MemberData(nameof(Templates))]
    public void A_template_names_itself_and_takes_the_package_version_from_one_placeholder(string template)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentDirectory, template, ".template.config", "template.json")));
        var root = json.RootElement;

        Assert.Equal(template, root.GetProperty("shortName").GetString());
        Assert.StartsWith("Klyroo.Templates.", root.GetProperty("identity").GetString());
        Assert.True(root.TryGetProperty("sourceName", out _));

        // The pre-pack target of Klyroo.Templates.csproj replaces this value with the version being packed. A second place that carries a version would
        // go stale at the next release.
        var version = root.GetProperty("symbols").GetProperty("KlyrooVersion");
        Assert.Equal("generated", version.GetProperty("type").GetString());
        Assert.Equal("constant", version.GetProperty("generator").GetString());
        Assert.Equal("0.0.0-unstamped", version.GetProperty("parameters").GetProperty("value").GetString());
        Assert.Equal("KLYROO_VERSION", version.GetProperty("replaces").GetString());
    }

    [Theory]
    [MemberData(nameof(Templates))]
    public void Each_option_of_a_template_has_a_description_of_its_own(string template)
    {
        // What dotnet new --help prints. klyroo-admin once showed the description of the template for every option and every choice.
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentDirectory, template, ".template.config", "template.json")));
        var root = json.RootElement;
        var descriptions = new List<string?>();
        if (root.TryGetProperty("description", out var own)) descriptions.Add(own.GetString());
        foreach (var symbol in root.GetProperty("symbols").EnumerateObject().Where(s => s.Value.GetProperty("type").GetString() == "parameter"))
        {
            descriptions.Add(symbol.Value.GetProperty("description").GetString());
            if (!symbol.Value.TryGetProperty("choices", out var choices)) continue;
            descriptions.AddRange(choices.EnumerateArray().Select(c => c.GetProperty("description").GetString()));
        }

        Assert.DoesNotContain(descriptions, string.IsNullOrWhiteSpace);
        Assert.Equal(descriptions.Distinct(), descriptions);
    }

    [Theory]
    [MemberData(nameof(Templates))]
    public void No_template_file_has_a_hard_coded_package_version(string template)
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(ContentDirectory, template), "*", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}.template.config{Path.DirectorySeparatorChar}") || !IsText(file)) continue;
            var text = File.ReadAllText(file);
            Assert.DoesNotMatch(@"Klyroo\.[A-Za-z.]+"" Version=""\d", text);
            Assert.DoesNotContain("0.1.0-preview", text);
        }
    }

    [Theory]
    [MemberData(nameof(Templates))]
    public void The_Microsoft_packages_of_a_template_have_the_versions_the_libraries_are_built_and_tested_with(string template)
    {
        // A generated app pins these versions: an older patch than the one of Directory.Packages.props can carry an advisory that the
        // repository already moved past (Microsoft.Extensions.Validation 10.0.15, GHSA-rqwp-67g9-2w53, through Components.Forms).
        var props = XDocument.Load(Path.Combine(Root, "Directory.Packages.props"));
        string Tested(bool net10) => props.Root!.Elements("ItemGroup")
            .Where(g => ((string?)g.Attribute("Condition") ?? "").Contains(net10 ? "== 'net10.0'" : "!= 'net10.0'", StringComparison.Ordinal))
            .Elements("PackageVersion")
            .Single(p => (string?)p.Attribute("Include") == "Microsoft.AspNetCore.Components.WebAssembly")
            .Attribute("Version")!.Value;

        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentDirectory, template, ".template.config", "template.json")));
        if (!json.RootElement.GetProperty("symbols").TryGetProperty("DotnetPackageVersion", out var symbol)) return;
        var cases = symbol.GetProperty("parameters").GetProperty("cases").EnumerateArray()
            .ToDictionary(c => c.GetProperty("condition").GetString()!, c => c.GetProperty("value").GetString());

        Assert.Equal(Tested(net10: true), cases["(Framework == \"net10.0\")"]);
        Assert.Equal(Tested(net10: false), cases["(Framework == \"net11.0\")"]);
    }

    [Theory]
    [MemberData(nameof(Templates))]
    public void A_template_targets_the_framework_that_the_Framework_parameter_picks(string template)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(ContentDirectory, template, ".template.config", "template.json")));
        var symbols = json.RootElement.GetProperty("symbols");

        var framework = symbols.GetProperty("Framework");
        Assert.Equal("choice", framework.GetProperty("datatype").GetString());
        Assert.Equal("net10.0", framework.GetProperty("defaultValue").GetString());
        Assert.Equal("KLYROO_TFM", framework.GetProperty("replaces").GetString());
        Assert.Equal(["net10.0", "net11.0"], framework.GetProperty("choices").EnumerateArray().Select(c => c.GetProperty("choice").GetString()).ToArray());

        // A project file names no target framework of its own, or the parameter would not reach it.
        var hardCoded = new Regex(@"<TargetFrameworks?>[^<]*net\d+\.0|net\d+\.0-(android|ios|maccatalyst|windows)");
        foreach (var file in Directory.EnumerateFiles(Path.Combine(ContentDirectory, template), "*.csproj", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotMatch(hardCoded, text);
            Assert.Contains("KLYROO_TFM", text);
        }
    }

    [Theory]
    [InlineData("klyroo-saas")]
    [InlineData("klyroo-admin")]
    [InlineData("klyroo-maui")]
    public void The_markup_only_uses_classes_that_a_loaded_stylesheet_defines(string template)
    {
        var ui = Path.Combine(Root, "..", "klyroo-ui", "src", "Klyroo.UI", "wwwroot", "klyroo.css");
        Assert.SkipUnless(File.Exists(ui), "klyroo-ui is not next to this repository.");

        var defined = ClassesOf(ui);
        defined.UnionWith(ClassesOf(Path.Combine(Root, "src", "Klyroo.Stack", "wwwroot", "klyroo-stack.css")));
        foreach (var css in Directory.EnumerateFiles(Path.Combine(ContentDirectory, template), "*.css", SearchOption.AllDirectories)) defined.UnionWith(ClassesOf(css));

        var missing = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(ContentDirectory, template), "*.*", SearchOption.AllDirectories).Where(f => f.EndsWith(".razor") || f.EndsWith(".html")))
        {
            foreach (Match attribute in ClassAttribute().Matches(File.ReadAllText(file)))
            {
                foreach (var token in attribute.Groups["value"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    // Names the Blazor framework or a script of the page uses, not styles.
                    if (token is "reload" or "dismiss") continue;
                    if (!defined.Contains(token)) missing.Add($"{Path.GetFileName(file)}: {token}");
                }
            }
        }

        Assert.True(missing.Count == 0, "Classes that no stylesheet of the template defines:\n" + string.Join('\n', missing));
    }

    [Fact]
    public void The_maui_app_keeps_its_page_between_the_system_bars_and_above_the_keyboard()
    {
        // One without the other leaves the fields at the bottom behind the keyboard of Android, and no build says so.
        var app = Path.Combine(ContentDirectory, "klyroo-maui");
        Assert.Equal("All", (string?)XDocument.Load(Path.Combine(app, "MainPage.xaml")).Root!.Attribute("SafeAreaEdges"));
        Assert.Contains("UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize)", File.ReadAllText(Path.Combine(app, "App.xaml.cs")));
    }

    private static bool IsText(string file) => Path.GetExtension(file) is not (".png" or ".ico" or ".jpg" or ".svg");

    private static HashSet<string> ClassesOf(string cssFile)
    {
        var classes = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in CssClass().Matches(File.ReadAllText(cssFile))) classes.Add(Unescape().Replace(match.Groups[1].Value, "$1"));
        return classes;
    }

    // class="a b" and Class="a b" with no Razor expression inside.
    [GeneratedRegex(@"\b[cC]lass=""(?<value>[^""@{}]*)""")]
    private static partial Regex ClassAttribute();

    [GeneratedRegex(@"\.((?:\\.|[A-Za-z0-9_-])+)")]
    private static partial Regex CssClass();

    [GeneratedRegex(@"\\(.)")]
    private static partial Regex Unescape();
}
