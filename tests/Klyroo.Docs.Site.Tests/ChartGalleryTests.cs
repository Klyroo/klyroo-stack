using System.Reflection;
using System.Text.RegularExpressions;
using Klyroo.Charts;
using Klyroo.Docs.Site.Content;
using Klyroo.Docs.Site.Library;
using Klyroo.Stack;
using Klyroo.Stack.Site.Client.Examples.Plots;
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
    private static readonly IReadOnlyList<PlotExample> All = [.. PlotCatalog.Families.SelectMany(f => f.Examples)];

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
        var components = typeof(PlotCatalog).Assembly.GetTypes().Where(t => t.Namespace == typeof(PlotCatalog).Namespace && typeof(IComponent).IsAssignableFrom(t));
        Assert.Equal(components.Select(t => t.Name).Order(), All.Select(e => e.Type.Name).Order());
        Assert.Equal(All.Count, All.Select(e => e.Id).Distinct().Count());
        Assert.All(All, e => Assert.Matches("^[a-z][a-z0-9-]*$", e.Id));
    }

    [Fact]
    public async Task Every_chart_draws_something_and_has_a_name()
    {
        foreach (var example in All)
        {
            var html = await Render(example.Type);
            Assert.True(html.Contains("<kly-plot"), $"{example.Type.Name} has no chart.");
            Assert.False(html.Contains("data-slot=\"empty\""), $"{example.Type.Name} is empty.");
            Assert.Contains("AriaLabel=\"", example.Source);
            // Fixed colors would not follow the theme the reader picks.
            Assert.DoesNotMatch(new Regex("\"#[0-9a-fA-F]{3,8}\""), example.Source);
        }
    }

    [Fact]
    public void Together_they_use_everything_the_library_draws()
    {
        var source = string.Join('\n', All.Select(e => e.Source));
        static IEnumerable<string> Factories(Type type) => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(m => $"{type.Name}.{m.Name}").Distinct();
        // The first name of each enum is the default, which a chart has without a word. The two other steps differ from StepAfter by where the change falls.
        static IEnumerable<string> Names<T>(params string[] without) where T : struct, Enum => Enum.GetNames<T>().Except(without).Select(n => $"{typeof(T).Name}.{n}");
        var expected = Factories(typeof(Mark)).Concat(Factories(typeof(ChartTransform)))
            .Concat(Names<ChartArrange>("Auto", "Stack")).Concat(Names<ChartCurve>("Linear", "Step", "StepBefore")).Concat(Names<ChartScale>("Auto", "Linear"));
        var missing = expected.Where(name => !Regex.IsMatch(source, Regex.Escape(name) + @"\b")).ToList();
        Assert.True(missing.Count == 0, "No chart of the gallery uses " + string.Join(", ", missing));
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
    }

    [Fact]
    public void A_family_that_does_not_exist_stops_the_build()
    {
        using var repository = new FakeRepository();
        repository.Write("README.md", "# Klyroo.Charts\n\nCharts.\n");
        repository.Write("docs/examples.md", "# Examples\n\nText.\n\n```text charts=\"nothing\"\nx\n```\n");
        Assert.Contains("'nothing'", Assert.Throws<ContentException>(() => LibraryDocs.Load(repository.Root, "klyroo-charts", FakeRepository.Libraries)).Message);
    }
}
