using System.Reflection;
using System.Text.RegularExpressions;
using Klyroo.Charts;
using Klyroo.Docs.Site.Content;
using Klyroo.Docs.Site.Library;
using Klyroo.Stack;
using Klyroo.Stack.Site.Client.Examples.Plots;
using Klyroo.Stack.Site.Client.Examples.Plots.Options;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Docs.Site.Tests;

/// <summary>The chart gallery of https://charts.klyroo.xyz/examples/: what "every kind of chart" on the page has to mean.</summary>
public class ChartGalleryTests
{
    private static readonly IReadOnlyList<PlotExample> All = [.. PlotCatalog.All.SelectMany(f => f.Examples)];
    private static readonly IReadOnlyList<PlotExample> Kinds = [.. PlotCatalog.Families.SelectMany(f => f.Examples)];

    private static async Task<string> Render(Type type, Dictionary<string, object?>? parameters = null)
    {
        var services = new ServiceCollection().AddLogging();
        services.AddKlyrooStack();
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync(type, ParameterView.FromDictionary(parameters ?? []))).ToHtmlString());
    }

    [Fact]
    public void Every_chart_of_the_folder_is_listed_once()
    {
        var components = typeof(PlotCatalog).Assembly.GetTypes().Where(t => (t.Namespace == typeof(PlotCatalog).Namespace || t.Namespace == typeof(PlotOptions).Namespace) && typeof(IComponent).IsAssignableFrom(t));
        Assert.Equal(components.Select(t => t.Name).Order(), All.Select(e => e.Type.Name).Order());
        // Two charts of a page cannot share an anchor.
        Assert.All(All.GroupBy(e => e.Page), page => Assert.Equal(page.Count(), page.Select(e => e.Id).Distinct().Count()));
        Assert.Equal(PlotCatalog.All.Count(), PlotCatalog.All.Select(f => f.Id).Distinct().Count());
        Assert.All(All, e => Assert.Matches("^[a-z][a-z0-9-]*$", e.Id));
    }

    // What an example has to be without, because it is what the example shows.
    private static readonly Type[] Empty = [typeof(OptionEmpty)], FixedColors = [typeof(OptionColorHex), typeof(OptionSvgTheme)];

    public static TheoryData<string> Families => [.. PlotCatalog.All.Select(f => f.Id)];

    [Theory]
    [MemberData(nameof(Families))]
    public async Task Every_chart_draws_something_and_has_a_name(string family)
    {
        foreach (var example in PlotCatalog.Find(family)!.Examples)
        {
            var html = await Render(example.Type);
            // A file is an SVG with no component around it, and its name is an argument of ChartSvg.Write.
            var file = family == "export-options";
            Assert.True(html.Contains(file ? "<svg" : "<kly-plot"), $"{example.Type.Name} has no chart.");
            Assert.True(html.Contains("data-slot=\"empty\"") == Empty.Contains(example.Type), $"{example.Type.Name} is empty.");
            if (!file) Assert.Contains("AriaLabel=\"", example.Source);
            // Fixed colors would not follow the theme the reader picks.
            if (!FixedColors.Contains(example.Type)) Assert.DoesNotMatch(new Regex("\"#[0-9a-fA-F]{3,8}\""), example.Source);
        }
    }

    [Fact]
    public void Together_they_use_everything_the_library_draws()
    {
        var source = string.Join('\n', Kinds.Select(e => e.Source));
        static IEnumerable<string> Factories(Type type) => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(m => $"{type.Name}.{m.Name}").Distinct();
        // The first name of each enum is the default, which a chart has without a word. The two other steps differ from StepAfter by where the change falls.
        static IEnumerable<string> Names<T>(params string[] without) where T : struct, Enum => Enum.GetNames<T>().Except(without).Select(n => $"{typeof(T).Name}.{n}");
        var expected = Factories(typeof(Mark)).Concat(Factories(typeof(ChartTransform)))
            .Concat(Names<ChartArrange>("Auto", "Stack")).Concat(Names<ChartCurve>("Linear", "Step", "StepBefore")).Concat(Names<ChartScale>("Auto", "Linear"));
        var missing = expected.Where(name => !Regex.IsMatch(source, Regex.Escape(name) + @"\b")).ToList();
        Assert.True(missing.Count == 0, "No chart of the gallery uses " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_option_is_drawn_in_an_example()
    {
        var source = string.Join('\n', PlotOptions.Families.SelectMany(f => f.Examples).Select(e => e.Source));
        // An option of a record is set in an initializer (Curve = ...), a parameter of the component as an attribute (Height="200").
        Type[] records = [.. typeof(ChartMark).Assembly.GetExportedTypes().Where(t => t.IsAssignableTo(typeof(ChartMark)) && !t.IsAbstract),
            typeof(ChartDefinition), typeof(ChartAxis), typeof(ChartFacet), typeof(ChartColorScale), typeof(ChartMargin), typeof(ChartStyle), typeof(ChartRenderOptions), typeof(ChartSvgTheme)];
        var options = records.SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.SetMethod is { IsPublic: true }).Select(p => (Type: t.Name.Split('`')[0], p.Name)))
            // A renderer that has no chart definition of its own sets it: an app sets that of the color scale.
            .Where(o => o is not (nameof(ChartRenderOptions), nameof(ChartRenderOptions.Patterns))).ToList();
        var missing = options.Where(o => !Regex.IsMatch(source, $@"\b{o.Name} = ")).Select(o => $"{o.Type}.{o.Name}")
            .Concat(typeof(KlyPlot).GetProperties().Where(p => p.GetCustomAttribute<ParameterAttribute>() is { CaptureUnmatchedValues: false } && !Regex.IsMatch(source, $@"\b{p.Name}=""|<{p.Name}>")).Select(p => $"KlyPlot.{p.Name}"))
            .Concat(new[] { typeof(ChartArrange), typeof(ChartCurve), typeof(ChartScale), typeof(ChartFocus), typeof(ChartAnchor), typeof(ChartYAxis), typeof(ChartAxes), typeof(KlyChartTable) }
                .SelectMany(t => Enum.GetNames(t).Except(["Auto"]).Select(n => $"{t.Name}.{n}")).Where(n => !Regex.IsMatch(source, Regex.Escape(n) + @"\b")))
            .Distinct().ToList();
        Assert.True(options.Count > 60, "The options were not found.");
        Assert.True(missing.Count == 0, "No example shows " + string.Join(", ", missing));
    }

    [Fact]
    public async Task Every_theme_has_its_colors_and_its_code()
    {
        Assert.Equal(ChartThemes.All.Count, ChartThemes.All.Select(t => t.Id).Distinct().Count());
        var palettes = typeof(KlyPalette).GetProperties(BindingFlags.Public | BindingFlags.Static).Select(p => p.Name).ToHashSet();
        foreach (var theme in ChartThemes.All)
        {
            var css = await Render(typeof(KlyThemeStyle), new() { ["Scope"] = "." + theme.Class, ["Colors"] = theme.Colors });
            Assert.Contains($".{theme.Class}{{", css.Replace(" ", ""));
            Assert.Contains($".dark .{theme.Class}", css);
            Assert.All(Regex.Matches(theme.Code, @"KlyPalette\.(\w+)").Select(m => m.Groups[1].Value), name => Assert.Contains(name, palettes));
        }
        Assert.Contains("options.Colors.Primary = KlyPalette.Blue;", ChartThemes.All.Single(t => t.Id == "ocean").Code);
    }

    [Fact]
    public void A_page_lists_its_charts_in_its_contents()
    {
        const string html = "<h2 id=\"a\">A</h2><!--charts:themes--><!--charts:finance--><h2 id=\"b\">B</h2>";
        var headings = Demos.WithCharts(html, [new("a", "A", 2), new("b", "B", 2)]);
        Assert.Equal(["a", "candlesticks", "bollinger-bands", "b"], headings.Select(h => h.Id));
        Assert.Equal(["finance"], Demos.ChartFamilies(html));
        Assert.Equal("<!--charts:lines-->", Demos.ChartsMarker("text charts=\"lines\""));
        Assert.Null(Demos.ChartsMarker("text"));
        // The compact view links to the charts of another page: they are not in the contents of this one.
        Assert.Equal("<!--charts:bar-options/compact-->", Demos.ChartsMarker("text charts=\"bar-options\" view=\"compact\""));
        Assert.Equal(["a"], Demos.WithCharts("<h2 id=\"a\">A</h2><!--charts:finance/compact-->", [new("a", "A", 2)]).Select(h => h.Id));
        Assert.Equal("<!--plot:PlotLine-->", Demos.PlotMarker("csharp plot=\"PlotLine\""));
    }

    [Theory]
    [InlineData("text charts=\"nothing\"", "'nothing'")]
    [InlineData("text charts=\"lines\" view=\"tiny\"", "'tiny'")]
    [InlineData("csharp plot=\"PlotNothing\"", "'PlotNothing'")]
    public void A_chart_that_does_not_exist_stops_the_build(string info, string named)
    {
        using var repository = new FakeRepository();
        repository.Write("README.md", "# Klyroo.Charts\n\nCharts.\n");
        repository.Write("docs/examples.md", $"# Examples\n\nText.\n\n```{info}\nx\n```\n");
        Assert.Contains(named, Assert.Throws<ContentException>(() => LibraryDocs.Load(repository.Root, "klyroo-charts", FakeRepository.Libraries)).Message);
    }
}
