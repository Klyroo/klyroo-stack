namespace Klyroo.Stack.Site.Client.Examples.Plots;

/// <summary>A chart of the gallery: a Razor component of this folder, whose source is the code the gallery shows.</summary>
/// <param name="Type">The component.</param>
/// <param name="Title">The name of the chart.</param>
/// <param name="Description">What the chart is for, or the option that makes it.</param>
public sealed record PlotExample(Type Type, string Title, string Description)
{
    /// <summary>The page of the documentation that shows the chart with its code.</summary>
    public string Page { get; init; } = "examples";

    /// <summary>Whether the example holds several charts side by side, and takes the whole width of the page.</summary>
    public bool Wide { get; init; }

    /// <summary>The anchor of the chart in its page.</summary>
    public string Id { get; } = Slug(Title);

    /// <summary>The source of the component, as the reader would write it in an app.</summary>
    public string Source
    {
        get
        {
            using var stream = Type.Assembly.GetManifestResourceStream($"example:{Type.Name}")
                ?? throw new InvalidOperationException($"The source of {Type.Name} is not embedded.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().TrimEnd();
        }
    }

    private static string Slug(string title) =>
        string.Join('-', title.ToLowerInvariant().Split([' ', ',', '\''], StringSplitOptions.RemoveEmptyEntries));
}

/// <summary>A group of charts that answer the same question.</summary>
/// <param name="Id">The name a page of the documentation asks for: <c>charts="lines"</c> in a fence.</param>
/// <param name="Examples">Its charts, from the simplest.</param>
public sealed record PlotFamily(string Id, IReadOnlyList<PlotExample> Examples);

/// <summary>
/// The charts of the gallery of https://charts.klyroo.xyz/examples/. A test checks that each component of this folder is listed once, that each one draws something, and that
/// together they use every mark, scale, arrangement, curve and transform of Klyroo.Charts.
/// </summary>
public static class PlotCatalog
{
    public static readonly IReadOnlyList<PlotFamily> Families =
    [
        new("lines",
        [
            Of<PlotLine>("Line", "One measure over an order. The shortest chart there is."),
            Of<PlotLineSeries>("Several series", "ColorBy splits the rows. Each series has its color and its line in the legend."),
            Of<PlotLineMoving>("Moving average", "A noisy measure in the background, and its mean over 14 days on top."),
            Of<PlotLineStep>("Step line", "A value that holds until the next change: a rate, a price list, a stock."),
            Of<PlotLineGaps>("Missing values", "A null breaks the line, so an outage shows as a hole instead of a straight line."),
            Of<PlotTime>("Ten thousand points", "Downsample keeps the 300 rows that hold the shape, spikes included."),
            Of<PlotLineSlope>("Slope", "Two moments joined by a line, named at each end instead of in a legend."),
            Of<PlotLineBump>("Bump", "Ranks over time, on an axis that runs from the first place down."),
            Of<PlotLineCycle>("Connected scatter", "Two measures that move together over time, joined in the order of the rows."),
            Of<PlotLineSpark>("Sparkline", "No axis and no margin: the shape of a measure next to its number."),
        ]),
        new("areas",
        [
            Of<PlotArea>("Area", "A quantity from zero, with its goal."),
            Of<PlotAreaStacked>("Stacked area", "A total and what it is made of."),
            Of<PlotAreaShare>("Share over time", "The same stack as percentages, when the total is not the point."),
            Of<PlotAreaStream>("Stream", "Stacked around the middle: the thickness of each series is what you read."),
            Of<PlotAreaRange>("Range", "The surface between two values, with the mean as a line."),
            Of<PlotAreaForecast>("Forecast", "A solid line for what happened, a dashed one for what is expected, and a margin that widens."),
            Of<PlotAreaOverlap>("Overlapping areas", "Two shapes over one another, to compare them."),
        ]),
        new("bars",
        [
            Of<PlotBar>("Bar", "One value per category, always from zero."),
            Of<PlotBarHorizontal>("Horizontal bar", "Long names read better on the left of the bars."),
            Of<PlotBarStacked>("Stacked bar", "A total by category and its parts, against a target."),
            Of<PlotBarGrouped>("Grouped bar", "Series side by side, when their difference matters more than their sum."),
            Of<PlotBarShare>("Share of each answer", "Every bar is 100%, for a survey."),
            Of<PlotBarSigned>("Gains and losses", "Values on both sides of zero, with a color for each sign."),
            Of<PlotBarLine>("Bars and a line", "Two marks over the same axes make a combined chart."),
            Of<PlotBarWaterfall>("Waterfall", "How a total became another, change after change."),
            Of<PlotBarGantt>("Gantt", "Bars between two dates: the tasks of a plan and the current day."),
            Of<PlotBarPyramid>("Population pyramid", "Two groups back to back on one axis."),
            Of<PlotBarBullet>("Bullet", "A measure, its target and its scale in one line."),
            Of<PlotBarFunnel>("Funnel", "What is left after each step, around a common middle."),
            Of<PlotLollipop>("Lollipop", "A dot at the end of a thin line: lighter than a bar when there are many."),
            Of<PlotDumbbell>("Dumbbell", "The distance between two values of each category."),
        ]),
        new("shares",
        [
            Of<PlotPie>("Pie", "A few parts of a whole, with the share written on each."),
            Of<PlotDonut>("Donut", "A pie with room for the total in the middle."),
            Of<PlotGauge>("Progress ring", "One share of a limit, as a ring with two slices."),
            Of<PlotTreemap>("Treemap", "Many parts of a whole, as tiles whose area is their value."),
            Of<PlotWaffle>("Waffle", "One hundred squares, one for each percent."),
        ]),
        new("distributions",
        [
            Of<PlotHistogram>("Histogram", "How many rows fall in each interval. Bin picks round limits."),
            Of<PlotHistogramDensity>("Histogram and density", "The counts, and the smooth curve they follow."),
            Of<PlotBox>("Box plot", "Median, middle half, reach and outliers of each category."),
            Of<PlotBoxHorizontal>("Horizontal box plot", "The same summary, with long names on the left."),
            Of<PlotViolin>("Violin", "The whole shape of the spread, drawn by a custom mark."),
            Of<PlotRidge>("Ridgeline", "One density per group, each on its own base line."),
            Of<PlotStrip>("Strip plot", "Every row as a dot, when there are few enough to show them all."),
            Of<PlotCumulative>("Cumulative share", "Which share of the rows is below a value, with the 95th percentile."),
        ]),
        new("relations",
        [
            Of<PlotScatter>("Scatter", "Two measures of each row, and its group as a color and a symbol."),
            Of<PlotRegression>("Regression", "The line that fits the dots, and how well it does."),
            Of<PlotBubble>("Bubble", "A third measure as the area of the dot, on a log axis."),
            Of<PlotScatterScale>("Color by a number", "A third measure as a shade, with its scale under the chart."),
            Of<PlotQuadrant>("Quadrant", "Two rules cut the plot in four, and each dot has its name."),
            Of<PlotErrorBars>("Error bars", "A value and its margin."),
            Of<PlotArrows>("Arrows", "A direction and a strength at each place."),
        ]),
        new("matrices",
        [
            Of<PlotHeatmap>("Heatmap", "Two categories and a value, written in its cell where it fits."),
            Of<PlotHeatmapDiverging>("Diverging heatmap", "Two colors that part from zero."),
            Of<PlotCorrelation>("Correlation matrix", "A scale fixed from -1 to 1."),
            Of<PlotCalendar>("Calendar", "A column per week and a row per weekday."),
            Of<PlotPunchCard>("Punch card", "The size of a dot in place of a shade."),
        ]),
        new("profiles",
        [
            Of<PlotRadar>("Radar", "Several criteria of a few things, around one center."),
            Of<PlotParallel>("Parallel coordinates", "The same question on parallel axes, for more rows."),
            Of<PlotSankey>("Sankey", "Quantities that flow from one step to the next."),
        ]),
        new("finance",
        [
            Of<PlotCandles>("Candlesticks", "Open, high, low and close: a link for the reach, a bar for the body."),
            Of<PlotBands>("Bollinger bands", "The price, its mean and two standard deviations around it."),
        ]),
        new("scales",
        [
            Of<PlotLog>("Log scale", "Each step multiplies the value: growth over several orders of magnitude."),
            Of<PlotSymlog>("Symlog scale", "Large and small values of both signs on one axis."),
            Of<PlotSqrt>("Square root scale", "Spreads the small values out without losing zero."),
            Of<PlotSecondAxis>("Two units", "A second axis on the right, for a measure in another unit."),
            Of<PlotLongLabels>("Long labels", "Names that do not fit side by side are tilted, and the longest ones shortened. They never overlap."),
        ]),
        new("panels",
        [
            Of<PlotFacets>("Small multiples", "One panel per value of a field, on the same scales, with the goal in each one."),
        ]),
        new("interaction",
        [
            Of<PlotZoom>("Zoom", "A year of prices opened on three months. The wheel, a drag, two fingers, the keys and the buttons zoom in an interactive page: here the code runs on no server."),
            Of<PlotBrush>("Selection", "A drag over the dots selects some, and your code gets the bounds in the units of the data. It needs an interactive page."),
            Of<PlotOverview>("Overview and detail", "The selection of the small chart is what the large one shows. It needs an interactive page."),
        ]),
        new("annotations",
        [
            Of<PlotTarget>("Limits and periods", "Bands behind the line, a rule over it, each with its name."),
            Of<PlotLabels>("Values on the bars", "A text per row in place of the axis."),
            Of<PlotNote>("A drawing of your own", "Lines, shapes and texts placed with the scales of the chart."),
        ]),
    ];

    /// <summary>The kinds of charts and the options: every family a page can ask for.</summary>
    public static IEnumerable<PlotFamily> All => Families.Concat(Options.PlotOptions.Families);

    /// <summary>The family of that name, or null.</summary>
    public static PlotFamily? Find(string id) => All.FirstOrDefault(f => f.Id == id);

    /// <summary>The chart drawn by the component of that name, or null.</summary>
    public static PlotExample? Example(string component) => All.SelectMany(f => f.Examples).FirstOrDefault(e => e.Type.Name == component);

    private static PlotExample Of<T>(string title, string description) where T : Microsoft.AspNetCore.Components.IComponent => new(typeof(T), title, description);
}
