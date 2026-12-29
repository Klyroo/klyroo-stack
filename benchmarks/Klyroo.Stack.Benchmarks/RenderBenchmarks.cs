using BenchmarkDotNet.Attributes;
using Klyroo.Dashboard;
using Klyroo.Display;
using Klyroo.Query;
using Klyroo.Table;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Klyroo.Stack.Benchmarks;

/// <summary>
/// The components, rendered to HTML as static server rendering does (<see cref="HtmlRenderer"/>): the C# cost of a first render, without a browser.
/// The theme cache is warm, as in a running app.
/// </summary>
[MemoryDiagnoser]
public class RenderBenchmarks
{
    private ServiceProvider _services = null!;
    private Deal[] _deals = [];
    private string _code = "";
    private double[] _values = [];
    private string[] _labels = [];

    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddKlyrooStack();
        services.AddSingleton<NavigationManager, FixedNavigation>();
        services.AddSingleton<IJSRuntime, NoJs>();
        _services = services.BuildServiceProvider();
        _deals = Data.Deals(1_000);
        _code = string.Concat(Enumerable.Repeat("public static int Add(int left, int right) => left + right; // sum\n", 100));
        _values = [.. Enumerable.Range(0, 365).Select(i => Math.Sin(i / 20.0) * 50 + 60)];
        _labels = [.. Enumerable.Range(0, 365).Select(i => "Day " + i)];
    }

    [GlobalCleanup]
    public async Task Cleanup() => await _services.DisposeAsync();

    [Benchmark(Description = "200 buttons")]
    public Task<int> Buttons() => Render(b =>
    {
        for (var i = 0; i < 200; i++)
        {
            b.OpenComponent<KlyButton>(0);
            b.AddComponentParameter(1, nameof(KlyButton.Label), "Save");
            b.CloseComponent();
        }
    });

    [Benchmark(Description = "KlyTable, 1,000 rows of 4 columns")]
    public Task<int> Table() => Render(b =>
    {
        b.OpenComponent<KlyTable<Deal>>(0);
        b.AddComponentParameter(1, nameof(KlyTable<Deal>.Items), _deals);
        b.AddComponentParameter(2, nameof(KlyTable<Deal>.ChildContent), (RenderFragment)(c =>
        {
            Column<int>(c, "Id", d => d.Id);
            Column<string>(c, "Name", d => d.Name);
            Column<string>(c, "Region", d => d.Region);
            Column<decimal>(c, "Amount", d => d.Amount);
        }));
        b.CloseComponent();
    });

    [Benchmark(Description = "KlyDataList, page of 100 rows")]
    public Task<int> DataList() => Render(b =>
    {
        b.OpenComponent<KlyDataList<Deal>>(0);
        b.AddComponentParameter(1, nameof(KlyDataList<Deal>.Schema), Data.ListSchema);
        b.AddComponentParameter(2, nameof(KlyDataList<Deal>.Items), _deals);
        b.AddComponentParameter(3, nameof(KlyDataList<Deal>.Label), "Deals");
        b.CloseComponent();
    });

    [Benchmark(Description = "KlyCodeBlock, 100 lines of C#")]
    public Task<int> CodeBlock() => Render(b =>
    {
        b.OpenComponent<KlyCodeBlock>(0);
        b.AddComponentParameter(1, nameof(KlyCodeBlock.Code), _code);
        b.AddComponentParameter(2, nameof(KlyCodeBlock.Language), (CodeLanguage?)CodeLanguage.CSharp);
        b.CloseComponent();
    });

    [Benchmark(Description = "KlyDashboardChart, a line of 365 points")]
    public Task<int> Chart() => Render(b =>
    {
        b.OpenComponent<KlyDashboardChart>(0);
        b.AddComponentParameter(1, nameof(KlyDashboardChart.Type), DashboardChartType.Line);
        b.AddComponentParameter(2, nameof(KlyDashboardChart.Categories), (IReadOnlyList<string>)_labels);
        b.AddComponentParameter(3, nameof(KlyDashboardChart.Series), (IReadOnlyList<DashboardChartSeries>)[new DashboardChartSeries("sales", "Sales", _values)]);
        b.CloseComponent();
    });

    private static void Column<TValue>(RenderTreeBuilder b, string title, Func<Deal, TValue> field)
    {
        b.OpenComponent<KlyColumn<Deal, TValue>>(0);
        b.AddComponentParameter(1, nameof(KlyColumn<Deal, TValue>.Title), title);
        b.AddComponentParameter(2, nameof(KlyColumn<Deal, TValue>.Field), field);
        b.CloseComponent();
    }

    /// <summary>Renders a fragment and returns the length of its HTML.</summary>
    private async Task<int> Render(RenderFragment content)
    {
        await using var scope = _services.CreateAsyncScope();
        await using var renderer = new HtmlRenderer(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<Host>(ParameterView.FromDictionary(new Dictionary<string, object?> { [nameof(Host.ChildContent)] = content }));
            return output.ToHtmlString().Length;
        });
    }

    private sealed class Host : ComponentBase
    {
        [Parameter] public RenderFragment? ChildContent { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);
    }

    private sealed class FixedNavigation : NavigationManager
    {
        public FixedNavigation() => Initialize("https://localhost/", "https://localhost/deals");

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
        }
    }

    private sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => ValueTask.FromResult(default(TValue)!);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => ValueTask.FromResult(default(TValue)!);
    }
}
