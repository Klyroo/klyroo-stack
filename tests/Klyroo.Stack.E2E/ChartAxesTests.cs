namespace Klyroo.Stack.E2E;

/// <summary>
/// The time and number axes of the charts, with reference lines and bands: <c>KlyChart</c> on <c>/components/chart</c> (a time axis with a gap, a scatter with
/// bubbles) and <c>KlyDashboardChart</c> on <c>/components/dashboard-engine-charts</c> (<c>Times</c> with <c>TimeGap</c>, <c>References</c>,
/// <c>IndexReferences</c>, a scatter with <c>XValues</c> and <c>Sizes</c>), drawn by the server in every mode and read the same way from the keyboard and the table.
/// </summary>
public class ChartAxesTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private ILocator TimeChart => Page.GetByTestId("chart-time");
    private ILocator Scatter => Page.GetByTestId("chart-scatter");
    private ILocator DashboardTime => Page.GetByTestId("dashboard-chart-time");
    private ILocator DashboardScatter => Page.GetByTestId("dashboard-chart-scatter");

    private static async Task<string[]> Texts(ILocator chart) =>
        [.. (await chart.Locator("[data-slot=plot] svg text").AllTextContentsAsync()).Select(t => t.Replace('\u202F', ' ').Replace('\u00A0', ' '))];

    private static async Task<string[]> Trimmed(ILocator cells) => [.. (await cells.AllTextContentsAsync()).Select(t => t.Replace('\u202F', ' ').Trim())];

    // The header and data cells of a body row.
    private static Task<string[]> Cells(ILocator table, int row) => Trimmed(table.Locator("tbody tr").Nth(row).Locator("th, td"));

    // The accessible name of the chart, with the narrow no-break space ICU puts before AM and PM on the server (not in WebAssembly) read as a space.
    private static async Task<string> Label(ILocator chart) =>
        ((await chart.Locator("[data-slot=plot]").GetAttributeAsync("aria-label")) ?? "").Replace('\u202F', ' ').Replace('\u00A0', ' ');

    private static Task<double> Number(ILocator element, string script) => element.EvaluateAsync<double>(script);

    private static ILocator Reference(ILocator chart, string label) => chart.Locator("g[data-reference]", new() { HasText = label });

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task A_time_axis_places_the_readings_at_their_time_breaks_the_line_at_a_gap_and_draws_the_references(string mode)
    {
        await Open(mode, "chart");
        var chart = TimeChart;

        Assert.Equal("Line chart with 13 data points from 3/2/2026 8:00 AM to 3/2/2026 3:00 PM. Series: CPU (15% to 83%).", await Label(chart));
        // One tick per three hours, not one per reading.
        var texts = await Texts(chart);
        Assert.Equal(["9:00 AM", "12:00 PM", "3:00 PM"], texts.Where(t => t.EndsWith(" AM", StringComparison.Ordinal) || t.EndsWith(" PM", StringComparison.Ordinal)));
        Assert.Contains("Time", texts);
        Assert.Contains("CPU", texts);
        await Assertions.Expect(chart.Locator("g[data-hit]")).ToHaveCountAsync(13);
        // The hour without readings (TimeGap of an hour) breaks the line in two.
        await Assertions.Expect(chart.Locator("g[data-series='0'] > path")).ToHaveCountAsync(2);
        // The readings are placed by their time: the gap of 90 minutes is three times as wide as a step of 30.
        var centers = await chart.Locator("g[data-hit] path").EvaluateAllAsync<double[]>("points => points.map(p => { const b = p.getBBox(); return b.x + b.width / 2; })");
        var step = centers[1] - centers[0];
        Assert.Equal(3 * step, centers[7] - centers[6], 1);

        // The alert is a dashed line above the band of the normal range; the deployment is a vertical line at the time of the 10:00 reading.
        await Assertions.Expect(chart.Locator("g[data-reference]")).ToHaveCountAsync(3);
        var alert = Reference(chart, "Alert");
        var normal = Reference(chart, "Normal");
        var deploy = Reference(chart, "Deploy");
        await Assertions.Expect(alert).ToHaveAttributeAsync("data-color", "error");
        await Assertions.Expect(normal).ToHaveAttributeAsync("data-color", "success");
        await Assertions.Expect(normal.Locator("rect")).ToHaveCountAsync(1);
        var alertY = await Number(alert.Locator("line"), "l => +l.getAttribute('y1')");
        Assert.Equal(alertY, await Number(alert.Locator("line"), "l => +l.getAttribute('y2')"));
        Assert.True(alertY < await Number(normal.Locator("rect"), "r => +r.getAttribute('y')"), "the alert at 80% is above the normal range of 20% to 60%");
        var deployX = await Number(deploy.Locator("line"), "l => +l.getAttribute('x1')");
        Assert.Equal(deployX, await Number(deploy.Locator("line"), "l => +l.getAttribute('x2')"));
        Assert.Equal(centers[4], deployX, 1);

        // The table reads each reading with its time, and its caption names the references.
        var table = chart.GetByRole(AriaRole.Table);
        await Assertions.Expect(table.GetByRole(AriaRole.Row)).ToHaveCountAsync(14);
        Assert.Equal(["3/2/2026 8:00 AM", "35%"], await Cells(table, 0));
        await Assertions.Expect(table.Locator("caption")).ToContainTextAsync("Reference lines: Alert at 80%, Normal from 20% to 60%, Deploy at 3/2/2026 10:00 AM.");
    }

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task A_scatter_places_each_point_on_two_number_axes_and_sizes_its_bubble(string mode)
    {
        await Open(mode, "chart");
        var chart = Scatter;

        await Assertions.Expect(chart.Locator("[data-slot=plot]")).ToHaveAttributeAsync("aria-label",
            "Scatter chart with 7 data points from 1.1 to 2.5. Series: Sedans (27 to 44), SUVs (18 to 30).");
        var texts = await Texts(chart);
        Assert.Contains("Weight (t)", texts);
        Assert.Contains("Miles per gallon", texts);
        Assert.Contains("1.2", texts);
        // A bubble per car of its series; a car of the other body has no point in this one.
        await Assertions.Expect(chart.Locator("g[data-series='0'] > path")).ToHaveCountAsync(4);
        await Assertions.Expect(chart.Locator("g[data-series='1'] > path")).ToHaveCountAsync(3);
        await Assertions.Expect(chart.Locator("g[data-hit]")).ToHaveCountAsync(7);

        // The weight is a number axis: 1.3 t is twice as far from 1.1 t as 1.2 t would be, and the bubble of 250 hp is larger than the one of 90 hp.
        var sedans = await chart.Locator("g[data-series='0'] > path").EvaluateAllAsync<double[][]>(
            "paths => paths.map(p => { const b = p.getBBox(); return [b.x + b.width / 2, b.width]; })");
        var perTenth = (sedans[1][0] - sedans[0][0]) / 2;
        Assert.Equal(sedans[0][0] + 4 * perTenth, sedans[2][0], 1);
        Assert.True(sedans[3][1] > sedans[0][1] * 1.3, $"the bubble of 250 hp ({sedans[3][1]}) is larger than the one of 90 hp ({sedans[0][1]})");

        var table = chart.GetByRole(AriaRole.Table);
        Assert.Equal(["Weight (t)", "Sedans", "Size of Sedans", "SUVs", "Size of SUVs"], await Trimmed(table.Locator("thead th")));
        await Assertions.Expect(table.GetByRole(AriaRole.Row)).ToHaveCountAsync(8);
        Assert.Equal(["1.1", "44", "90", "", ""], await Cells(table, 0));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_arrow_keys_read_a_time_and_a_scatter_point_with_its_size(string mode)
    {
        await Open(mode, "chart");

        var plot = TimeChart.Locator("[data-slot=plot]");
        await plot.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(TimeChart.GetByRole(AriaRole.Status)).ToHaveTextAsync("3/2/2026 8:00 AM: CPU 35%");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(TimeChart.GetByRole(AriaRole.Status)).ToHaveTextAsync("3/2/2026 8:30 AM: CPU 45%");
        await Assertions.Expect(TimeChart.Locator("[data-slot=tooltip]")).ToContainTextAsync("8:30 AM");

        await Scatter.Locator("[data-slot=plot]").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Assertions.Expect(Scatter.GetByRole(AriaRole.Status)).ToHaveTextAsync("Weight (t): 1.1: Sedans 44, Size of Sedans 90");
        await Assertions.Expect(Scatter.Locator("[data-slot=tooltip]")).ToContainTextAsync("Size of Sedans");

        await AssertNoAccessibilityViolations();
    }

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task A_dashboard_chart_on_a_time_axis_draws_the_target_the_normal_range_the_release_and_the_sale(string mode)
    {
        await Open(mode, "dashboard-engine-charts");
        var chart = DashboardTime;

        await Assertions.Expect(chart.Locator("[data-slot=plot]")).ToHaveAttributeAsync("aria-label",
            "Line chart with 18 data points from 3/1/2026 to 3/21/2026. Series: Median (110 to 287).");
        var texts = await Texts(chart);
        // A tick a week, on the first day of the week of the culture: the culture data of WebAssembly can start it on a Monday where the server's starts it on a Sunday.
        var days = texts.Where(t => t.StartsWith("Mar ", StringComparison.Ordinal)).Select(t => int.Parse(t[4..], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Assert.Equal(3, days.Length);
        Assert.InRange(days[0], 1, 2);
        Assert.Equal([days[0], days[0] + 7, days[0] + 14], days);
        Assert.Contains("Milliseconds", texts);
        // The three days without data (TimeGap of two days) break the line in two.
        await Assertions.Expect(chart.Locator("g[data-series='0'] > path")).ToHaveCountAsync(2);
        await Assertions.Expect(chart.Locator("[data-hit]")).ToHaveCountAsync(18);

        await Assertions.Expect(chart.Locator("g[data-reference]")).ToHaveCountAsync(4);
        await Assertions.Expect(Reference(chart, "Target")).ToHaveAttributeAsync("data-color", "error");
        await Assertions.Expect(Reference(chart, "Normal")).ToHaveAttributeAsync("data-color", "success");
        await Assertions.Expect(Reference(chart, "Normal").Locator("rect")).ToHaveCountAsync(1);
        await Assertions.Expect(Reference(chart, "Release").Locator("line")).ToHaveCountAsync(1);
        // The sale weekend is a band two days wide, the release a line: both stand across the whole plot.
        var sale = Reference(chart, "Sale weekend").Locator("rect");
        await Assertions.Expect(sale).ToHaveCountAsync(1);
        var release = Reference(chart, "Release").Locator("line");
        Assert.Equal(await Number(release, "l => +l.getAttribute('x1')"), await Number(release, "l => +l.getAttribute('x2')"));
        Assert.True(await Number(sale, "r => +r.getAttribute('x')") > await Number(release, "l => +l.getAttribute('x1')"), "the sale (March 18) is after the release (March 7)");

        await Assertions.Expect(DashboardScatter.Locator("[data-slot=plot]")).ToHaveAttributeAsync("aria-label",
            "Scatter chart with 7 data points from 8.4 to 14.2. Series: Bags sold (190 to 760).");
        var scatterTexts = await Texts(DashboardScatter);
        Assert.Contains("Price per bag", scatterTexts);
        Assert.Contains("Bags sold", scatterTexts);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_table_view_and_the_CSV_of_a_dashboard_chart_write_dates_and_sizes(string mode)
    {
        await Open(mode, "dashboard-engine-charts");

        var view = DashboardTime.GetByRole(AriaRole.Button, new() { Name = "View as table" });
        await view.ClickAsync();
        await Assertions.Expect(view).ToHaveAttributeAsync("aria-pressed", "true");
        var table = DashboardTime.GetByRole(AriaRole.Table);
        await Assertions.Expect(table.Locator("tbody th, tbody td").First).ToHaveTextAsync("2026-03-01");
        await Assertions.Expect(table.GetByRole(AriaRole.Row)).ToHaveCountAsync(19);
        Assert.Equal(["2026-03-01", "140"], await Cells(table, 0));

        var download = await Page.RunAndWaitForDownloadAsync(() => DashboardTime.GetByRole(AriaRole.Button, new() { Name = "Download CSV" }).ClickAsync());
        Assert.Equal("checkout-response-time.csv", download.SuggestedFilename);
        var lines = (await File.ReadAllTextAsync(await download.PathAsync(), TestContext.Current.CancellationToken)).TrimStart('\uFEFF').Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Equal(19, lines.Length);
        Assert.Equal("\"Time\",\"Median\"", lines[0]);
        Assert.Equal("\"2026-03-01\",140", lines[1]);
        // March 12 to 14 have no row: the collector was down.
        Assert.Equal("\"2026-03-11\"", lines[11].Split(',')[0]);
        Assert.Equal("\"2026-03-15\"", lines[12].Split(',')[0]);

        var scatterView = DashboardScatter.GetByRole(AriaRole.Button, new() { Name = "View as table" });
        await scatterView.ClickAsync();
        await Assertions.Expect(scatterView).ToHaveAttributeAsync("aria-pressed", "true");
        // The table view takes the place of the chart and of the table it reads to assistive technology.
        var scatterTable = DashboardScatter.GetByRole(AriaRole.Table);
        await Assertions.Expect(scatterTable.Locator("thead th").First).ToHaveTextAsync("Category");
        await Assertions.Expect(scatterTable.GetByRole(AriaRole.Row)).ToHaveCountAsync(8);
        Assert.Equal(["Category", "Price per bag", "Bags sold", "Size of Bags sold"], await Trimmed(scatterTable.Locator("thead th")));
        Assert.Equal(["Ethiopia Yirgacheffe", "12.5", "410", "140"], await Cells(scatterTable, 0));

        await AssertNoAccessibilityViolations();
    }
}
