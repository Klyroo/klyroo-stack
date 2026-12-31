using Klyroo.Charts;
using Klyroo.UI;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class Catalog
{
    private static readonly ComponentDoc[] Chart =
    [
        new("chart", "Chart", "Data", "A line, area, bar, scatter or donut chart drawn as SVG by the server, with a tooltip, a legend and a data table, on a category, time or number axis, with reference lines and bands.",
            [new("Lines and areas", typeof(Examples.ChartLineExample), "Hover a column, or focus a chart and use the arrow keys, Home and End. The values are announced as the focus moves."),
             new("Bars", typeof(Examples.ChartBarExample), "Grouped, stacked and horizontal. The data table is behind a disclosure; by default it is visually hidden but still read by screen readers."),
             new("Donut", typeof(Examples.ChartDonutExample), "One slice per row, sized by the first category. Series differ by fill pattern as well as by color."),
             new("Funnel", typeof(Examples.ChartFunnelExample), "Type=Funnel draws one bar per row, sized by the first category relative to the largest step, with the share of the previous step, as a list of steps."),
             new("Time axis and reference lines", typeof(Examples.ChartTimeExample), "IndexScale=Time places each row at its DateTime, DateTimeOffset or DateOnly instead of an even slot, with ticks on whole minutes, hours, days, weeks, months or years labeled in the culture of the chart; Linear does the same with a numeric index. TimeGap breaks the line where two readings are farther apart than it. References draws a dashed line at a value or a band between two (KlyChartReference), and IndexReferences a line or a band on the index axis (KlyChartIndexReference): the axes stretch to include them, and the description read by a screen reader and the caption of the data table name them with their values."),
             new("Scatter and bubbles", typeof(Examples.ChartScatterExample), "Type=Scatter draws one mark per value, across at the index of its row (a number or a date) and up at its value, on a value axis that fits the values, with a grid both ways. Each series has a shape of its own as well as a color, and a null value leaves a row out of a series. Size on a category turns its marks into bubbles whose area grows with the size. The tooltip, the arrow keys, OnSelect and the data table (with a Size of column) work as on the other charts."),
             new("Selection", typeof(Examples.ChartSelectExample), "OnSelect reports the row, its index, the series, the value and the row item when a bar, point or slice is clicked, or chosen with Enter or Space on the row the arrow keys are on. Only a chart with a handler is clickable: it gets a pointer cursor and a keyboard hint that says Enter selects.")],
            [typeof(KlyChart<object, object>), typeof(KlyPlot)]),
    ];
}
