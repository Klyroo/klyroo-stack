using Microsoft.AspNetCore.Components;

namespace Klyroo.Stack.Site.Client.Examples.Plots.Options;

/// <summary>
/// The options of Klyroo.Charts, each drawn beside its other values: the pages https://charts.klyroo.xyz/mark-options/ and https://charts.klyroo.xyz/chart-options/. A test checks that every option of every mark, axis, color scale,
/// component and transform is in one of them.
/// </summary>
public static class PlotOptions
{
    public static readonly IReadOnlyList<PlotFamily> Families =
    [
        new("shared-options",
        [
            OfMark<OptionLabel>("Name of a series", "Label names what a mark draws, in the legend, the tooltip and the table. Two marks with a name bring a legend."),
            OfMark<OptionColor>("Color of a mark", "Color takes the name of a color of the theme. Without it, the mark has the next color of the palette."),
            OfMark<OptionColorBy>("Split into series", "ColorBy splits the rows of a mark. Each series has a color and its place in the legend."),
            OfMark<OptionDetail>("More in the tooltip", "Detail adds a text to the tooltip and the table, such as the name behind a dot. Point at the dots of both charts."),
            OfMark<OptionFocusable>("Out of reach", "A mark with Focusable = false is only a drawing: the tooltip, the keyboard and the table skip it. Use it for a trend or a background."),
            OfMark<OptionFacetBy>("Split into panels", "FacetBy draws one panel per value of a field, when the lines of ColorBy would cross each other."),
            OfMark<OptionSecondAxis>("Axis of a mark", "Axis = ChartYAxis.Secondary reads a mark on the right axis, which Y2 describes. Without it, small values in another unit are crushed."),
            OfMark<OptionId>("Style one layer", "Id is the name of the layer in the drawing (data-layer), for a class of your own or a test."),
        ]),
        new("line-options",
        [
            OfMark<OptionLineCurve>("Curves", "Curve is the shape between two values. Monotone never goes above or below them; the steps differ by where the change falls."),
            OfMark<OptionLineWidth>("Line width", "Width is the thickness in pixels, 2.5 by default."),
            OfMark<OptionLinePoints>("Points", "Points draws a dot on each value. Turn it on when the values are few or far apart."),
            OfMark<OptionLineDash>("Dashes", "Dash sets the lengths of the dashes and the gaps, for a forecast or a target. A line is solid without it."),
            OfMark<OptionLineSort>("Order of the points", "Values are joined along the x axis. Sort = false joins them in the order of the rows, for a path between two measures."),
            OfMark<OptionLineMissing>("Missing values in a line", "A null or a NaN breaks the line. Leave the row out instead, and the line goes straight over the hole."),
            OfMark<OptionTimeGap>("Holes in time", "TimeGap breaks a line or an area where two rows are farther apart than it, so an outage shows as a hole without a row for it."),
        ]),
        new("area-options",
        [
            OfMark<OptionAreaFrom>("Lower edge", "From gives the surface a lower edge: a range instead of a quantity from zero."),
            OfMark<OptionAreaArrange>("Stack, share, stream or overlap", "Arrange says how the series share a position. Stack is the default."),
            OfMark<OptionAreaCurve>("Shape of the edge", "An area takes the same curves as a line."),
            OfMark<OptionAreaLine>("Upper line", "Line = false leaves the surface alone, for a range behind another mark."),
            OfMark<OptionAreaOpacity>("Opacity", "Opacity is that of the top of the surface, from 0 to 1: 0.35 by default, and 0.9 for stacked series."),
            OfMark<OptionAreaFade>("Fade", "A surface alone fades toward the axis. Fade = false keeps one tone from top to bottom."),
        ]),
        new("bar-options",
        [
            OfMark<OptionBarDirection>("Vertical or horizontal", "BarY takes the category then the value. BarX takes the value then the category, and leaves room for long names."),
            OfMark<OptionBarArrange>("Stack, group, share or overlap bars", "Arrange says how the series of a category share its place."),
            OfMark<OptionBarFrom>("Start of a bar", "From makes a bar between two values: a range, a task, a step of a waterfall."),
            OfMark<OptionBarRadius>("Corners of the bars", "Radius rounds the end of a bar, never its base. It is 5 pixels by default."),
            OfMark<OptionBarMaxWidth>("Widest bar", "MaxWidth stops the bars of a chart with few categories from filling it. It is 56 pixels by default."),
        ]),
        new("dot-options",
        [
            OfMark<OptionDotRadius>("Radius of a dot", "Radius is in pixels. With Size, it is the radius of the largest dot."),
            OfMark<OptionDotSize>("A third measure as a size", "Size sets the area of a dot, and SizeLabel says what it measures in the tooltip and the table."),
            OfMark<OptionDotColor>("Color of the dots", "A text in ColorBy gives each group a color and a symbol. A number gives a shade along a scale."),
        ]),
        new("cell-options",
        [
            OfMark<OptionCellValue>("Values in the cells", "ShowValue writes the value in each cell that has room for it."),
            OfMark<OptionCellRadius>("Corners of the cells", "Radius rounds the corners, 4 pixels by default."),
            OfMark<OptionRect>("Rectangles", "RectY draws from zero over an interval, and Rect between two values on each axis."),
        ]),
        new("box-options",
        [
            OfMark<OptionBoxDirection>("Vertical or horizontal boxes", "BoxY and BoxX find the median, the quartiles and the outliers in your rows."),
            OfMark<OptionBoxMaxWidth>("Widest box", "MaxWidth is 48 pixels by default."),
        ]),
        new("guide-options",
        [
            OfMark<OptionRules>("Rules and bands", "A rule marks one value, a band the space between two. Both make the axis hold them, and the description of the chart names them."),
            OfMark<OptionRuleColor>("Color and name of a rule", "Label is optional, and Color takes a color of the theme."),
            OfMark<OptionLinkWidth>("Width of a link", "Mark.Link draws a segment per row between two places."),
            OfMark<OptionLinkArrow>("Head of a link", "Arrow draws a head at the second place, when the direction matters."),
        ]),
        new("text-options",
        [
            OfMark<OptionTextPlace>("Place of a text", "Dx moves a text to the right of its value and Dy below it, in pixels. A negative number is left or above."),
            OfMark<OptionTextAnchor>("Side of a text", "Anchor says which part of the text is at the value: its start, its middle or its end."),
            OfMark<OptionTextLook>("Look of a text", "Size is in pixels, Strong is a heavier weight, and Color a color of the theme."),
            OfMark<OptionTextOver>("Text over a shape", "Over says what is under a text. On the color of a shape the text turns black or white, whichever reads better; on the background it gets an edge that hides the lines behind it."),
        ]),
        new("custom-options",
        [
            OfMark<OptionShapes>("Four kinds of shapes", "A custom mark returns lines, rectangles, paths and texts. The frame gives the sides of the plot in pixels."),
            OfMark<OptionStyle>("Paint of a shape", "ChartStyle has the fill, its opacity, its gradient and one of three textures, then the stroke, its width, its opacity and its dash."),
            OfMark<OptionCustomValues>("Room for a custom mark", "The axes do not know what a custom mark draws. XValues and YValues name the values they have to hold."),
        ]),
        new("pie-options",
        [
            OfMark<OptionPieHole>("Hole of a donut", "InnerRadius is a share of the radius: 0 is a pie, and 0.95 the thinnest ring."),
            OfMark<OptionPieCenter>("Text in a donut", "Center is the main text, such as the total, and CenterLabel the smaller one under it."),
            OfMark<OptionPieShare>("Shares on the slices", "ShowShare writes the share on each slice that has room for it."),
            OfMark<OptionTreemapColor>("Groups of tiles", "Without ColorBy the tiles have one color. With it, the tiles of a group stay together."),
        ]),
        new("flow-options",
        [
            OfMark<OptionRadarMax>("Outer ring of a radar", "Max is the value of the outer ring. Without it, a round value above the data."),
            OfMark<OptionSankeyNode>("Width of the steps", "NodeWidth is the width of a step in pixels, 12 by default."),
            OfMark<OptionSankeyGap>("Space between the steps", "NodeGap is the space between two steps of a column, 14 pixels by default."),
        ]),
        new("scale-options",
        [
            Of<OptionScale>("Scale of the numbers", "The same five values on each scale. Log has no place for zero; Symlog has one, and takes negative values too."),
            Of<OptionScaleCategory>("Scale of the categories", "Band gives each category a width, for a bar. Point gives it a position, so a line reaches both sides of the plot."),
            Of<OptionScaleTime>("Scale of the dates", "Dates get a time scale, where a missing day leaves its space. Band puts them side by side instead."),
            Of<OptionDomain>("Order of the categories", "Domain sets the categories and their order. One without data keeps its place, and one that is not listed is left out."),
            Of<OptionMinMax>("Ends of an axis", "Min and Max fix the ends of an axis, so that several charts compare."),
            Of<OptionZero>("Zero on an axis", "Bars and areas start at zero, lines do not. Zero changes either."),
            Of<OptionNice>("Round ends", "Nice moves the ends of a scale out to round values. It is on for numbers and off for dates."),
            Of<OptionReverse>("Reversed axis", "Reverse runs an axis the other way: a rank, or a depth."),
        ]),
        new("axis-options",
        [
            Of<OptionAxisLabel>("Name of an axis", "Label names the axis on the chart, in the tooltip and in the table."),
            Of<OptionAxisGrid>("Grid lines", "By default only the axis of the values has a grid. Grid turns the lines of each axis on or off."),
            Of<OptionAxisVisible>("Hidden axis", "Visible = false removes the labels and the line of an axis. Its grid has its own option."),
            Of<OptionTicks>("Number of ticks", "Ticks is about how many you want. The scale keeps round values, and the labels never overlap."),
            Of<OptionFormat>("Format of the values", "Format is a .NET format string, written in the culture of the chart. The tooltip and the table use it too."),
            Of<OptionFormatter>("Format by a function", "Formatter writes a value as you like when no format string does. It receives the culture."),
            Of<OptionPadding>("Space between the bands", "Padding is the share of each band left empty, from 0 to 0.95."),
        ]),
        new("color-options",
        [
            Of<OptionPalette>("Colors of the series", "Palette replaces the colors of the series, in order. Each one is a color of the theme."),
            Of<OptionColorDomain>("A color for each series, always", "Domain fixes the order of the series, so each one keeps its color when another has no data."),
            Of<OptionColorHigh>("Color of a scale of numbers", "High is the color of the largest number. The low end fades into the background."),
            Of<OptionColorMiddle>("Two colors around a middle", "Middle makes the scale diverge: Low colors the values under it, and High the ones over it."),
            Of<OptionColorRange>("Range, name and format of the scale", "Min and Max fix the ends of the scale, to compare several charts. Label and Format are for its legend and the tooltip."),
            Of<OptionPatterns>("Textures and dashes", "Patterns gives each series a texture, a dash and a symbol as well as a color, for a print in black and white. KlyrooChartsOptions.Patterns turns it on for every chart of the app."),
            Of<OptionColorTokens>("Colors of the theme", "The names a chart takes as colors, each at full strength and at 0.3 with WithStrength. They follow the theme and the dark mode."),
            Of<OptionColorHex>("A fixed color", "A color can also be a hex value, for a brand. It stays the same in every theme, light or dark: change the theme to see the difference."),
        ]),
        new("chart-options",
        [
            Of<OptionLegend>("Legend", "The legend shows for several series and for a scale of numbers. Legend forces it on or off."),
            Of<OptionMargin>("Margins", "The space around the plot is measured from the labels. Margin fixes a side, to line several charts up."),
            Of<OptionOrder>("Order of the marks", "Marks are painted in their order: the last one is on top."),
            Of<OptionFocus>("What the pointer finds", "Point at each chart, or press Tab and the arrow keys. X gathers a column, Y a row, Nearest one item, and None removes the tooltip."),
        ]),
        new("facet-options",
        [
            Of<OptionFacetLayout>("Layout and titles of the panels", "Columns is how many panels are side by side. Domain picks them and their order, and Format or Formatter writes their titles."),
            Of<OptionFacetShared>("Shared scales", "Panels share their scales, so the same height means the same value. SharedX and SharedY free one of them, to compare shapes."),
        ]),
        new("interaction-options",
        [
            Of<OptionZoom>("Directions of the zoom", "Zoom says which axes the reader can zoom. The buttons need an interactive page: here the code runs on no server."),
            Of<OptionBrush>("Directions of the selection", "Brush says across which axes the reader selects. The Brush of the component is the selection itself, in values of the data."),
            Of<OptionViewport>("Part shown and selection, from code", "Viewport is the part that shows, also on a page that is not interactive. ViewportChanged and BrushChanged follow the reader, and ZoomControls removes the buttons."),
        ]),
        new("component-options",
        [
            Of<OptionSize>("Size of the drawing", "Height is the height of the drawing without its legend. Width is what the server draws for: in an interactive page the chart then fills its container, unless Responsive is false."),
            Of<OptionAnimate>("Entrance", "Animate draws the marks in when the chart appears, and not for a reader who asks their system for less motion. Reload the page to see it again."),
            Of<OptionTable>("Data table", "The table is always in the page. Hidden is for screen readers only, Visible shows it, and Toggle puts it behind a button."),
            Of<OptionEmpty>("No data", "A chart without rows says so in the language of the page. Empty shows what you want instead."),
            Of<OptionCulture>("Culture", "Numbers and dates follow the locale of the page. Culture sets another one for a chart."),
            Of<OptionUi>("Classes of each part", "Ui adds Tailwind classes to a part of one chart, and Class to the whole. To change every chart of the app, use AddKlyrooCharts."),
            Of<OptionNames>("What a screen reader says", "AriaLabel is the name of the chart. The description is written from the data, unless you give one with AriaDescription."),
            Of<OptionSelect>("Selection and legend", "OnSelect receives what the reader picks with a click or with Enter, and LegendToggle lets them hide a series. Both need an interactive page: here the code runs on no server, so a click does nothing."),
        ]),
        new("transform-options",
        [
            Of<OptionBin>("Intervals of a histogram", "Bin counts the rows by intervals. count is about how many you want: the limits stay round."),
            Of<OptionWindow>("Window of a moving average", "window is how many values each mean covers. A wide one is smoother, and later."),
            Of<OptionDensity>("Smoothness of a density", "bandwidth is how far each value spreads. The default follows the data; points is how many places of the curve are computed."),
            Of<OptionFit>("Fit of a line", "LinearRegression gives the line closest to the dots, and RSquared says how much of the variation it accounts for."),
            Of<OptionQuantile>("Quantiles", "Quantile finds the value under which a share of the rows are."),
            Of<OptionWaterfall>("Total of a waterfall", "Waterfall turns changes into steps. total names a last bar from zero, and without it there is none."),
            Of<OptionFold>("Columns into series", "Fold makes a series of each measure of a row, when your data has one column per series."),
            Of<OptionDownsample>("Rows to keep", "Downsample keeps the rows that carry the shape. Two thousand values look the same with 200, and lose their peaks with 20."),
        ]),
        new("export-options",
        [
            Of<OptionSvgTheme>("Colors of a file", "ChartSvg.Write makes a file with its colors in it, so it does not follow the theme of the page. Start from Light or Dark, and give it your colors with With."),
            Of<OptionSvgPage>("Background and font of a file", "Background = false lets the page show behind the file, and FontFamily sets its font."),
            Of<OptionHidden>("Series left out", "HiddenSeries leaves series out of a drawing, as a click on the legend does. The others keep their color."),
            Of<OptionTexts>("Words and culture of a file", "KlyPlot takes its words from Klyroo.UI, in 12 languages. For a file, a test or a native app, set them with Texts, and the format of the numbers with Culture."),
        ]),
    ];

    private static PlotExample OfMark<T>(string title, string description) where T : IComponent => new(typeof(T), title, description) { Page = "mark-options", Wide = true };

    private static PlotExample Of<T>(string title, string description) where T : IComponent => new(typeof(T), title, description) { Page = "chart-options", Wide = true };
}
