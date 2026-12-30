using Klyroo.Charts;

namespace Klyroo.Stack.Site.Client.Docs;

public static partial class KlyrooLibraryDocs
{
    private static LibraryDocTree BuildCharts() => new(
        "charts", "Klyroo.Charts", "#3b82f6",
        [
            new("", "Introduction & How It Works", "Getting Started",
                "Charts composed from marks, scales and transforms in C#. One definition is drawn as SVG in Blazor, on a native canvas in .NET MAUI and into an SVG file on a server.",
                [
                    new("overview", "What is Klyroo.Charts?",
                        Paragraphs:
                        [
                            "A chart is a ChartDefinition: a list of marks (bars, lines, dots, cells, links...), each with its own rows and typed lambdas, over scales they share. There is no list of chart types to choose from: a combined chart is two marks.",
                            "Render lays the definition out for a size and returns a ChartScene, a plain description of the drawing. KlyPlot draws that scene in Blazor, a view of Klyroo.Charts.Maui draws it natively and ChartSvg writes it to a file, so the three show the same chart."
                        ]),
                    new("packages", "Packages",
                        TableHeaders: ["Package", "Primary Exports", "Compatibility"],
                        TableRows:
                        [
                            new("Klyroo.Charts.Core", "ChartDefinition, Mark, ChartTransform, ChartScene, ChartSvg", "No dependency · IsAotCompatible=true · IsTrimmable=true"),
                            new("Klyroo.Charts", "KlyPlot, AddKlyrooCharts()", "Static SSR, Interactive Server, WebAssembly, Auto, .NET MAUI Blazor Hybrid")
                        ],
                        Callout: "The guides, the concepts and the API reference are at https://charts.klyroo.xyz/.")
                ]),

            new("installation", "Installation & Setup", "Getting Started",
                "Add the package, register it and load its stylesheet. Klyroo.Stack and Klyroo.Dashboard already bring Klyroo.Charts with them.",
                [
                    new("install", "1. Install the Package",
                        CodeSamples: [new("Terminal", "dotnet add package Klyroo.Charts --prerelease")]),
                    new("di", "2. Register and Style",
                        Paragraphs: ["Call AddKlyrooCharts() on the server, and in the .Client project with WebAssembly or Auto. AddKlyrooStack() already calls it, and klyroo-stack.css already holds the styles."],
                        CodeSamples:
                        [
                            new("Program.cs", "builder.Services.AddKlyrooCharts();"),
                            new("App.razor", """<link rel="stylesheet" href="@Assets["_content/Klyroo.Charts/klyroo-charts.css"]" />""")
                        ]),
                    new("first-chart", "3. Draw a Chart",
                        CodeSamples:
                        [
                            new("Sales.razor", """
                                <KlyPlot Definition="_chart" AriaLabel="Revenue by region" Table="KlyChartTable.Toggle" />

                                @code {
                                    private readonly ChartDefinition _chart = new()
                                    {
                                        Marks =
                                        [
                                            Mark.BarY(Sales, s => s.Month, s => s.Revenue) with { ColorBy = s => s.Region },
                                            Mark.RuleY(45_000, "Target"),
                                        ],
                                        Y = new() { Label = "Revenue", Format = "C0" },
                                    };
                                }
                                """)
                        ])
                ]),

            new("dashboard", "In a Dashboard", "Guides",
                "KlyDashboardPlot of Klyroo.Dashboard puts any definition in the frame of a dashboard block.",
                [
                    new("block", "KlyDashboardPlot",
                        Paragraphs:
                        [
                            "The block adds the skeleton, the error and the empty state of its Source, View as table, Download CSV and Expand. OnSelect receives a ChartSelection, whose Row<T>() is the row of your own data."
                        ],
                        CodeSamples:
                        [
                            new("Dashboard.razor", """<KlyDashboardPlot Title="Orders by hour" Source="_orders" Definition="_heatmap" Menu="true" OnSelect="PickHour" />""")
                        ],
                        Callout: "For bars, lines, areas or a donut of series by category, KlyDashboardChart takes less code and has totals and comparison series.")
                ]),

            new("api", "API Reference", "Reference",
                "The component of Klyroo.Charts and the main types of its headless core.",
                [
                    new("types", "Main Types",
                        TableHeaders: ["Type", "Package", "Role"],
                        TableRows:
                        [
                            new("ChartDefinition", "Klyroo.Charts.Core", "The marks, the scales and the texts of a chart."),
                            new("Mark", "Klyroo.Charts.Core", "The factories of the marks: BarY, LineY, AreaY, Dot, Cell, BoxY, Pie, Radar, Treemap, Sankey..."),
                            new("ChartTransform", "Klyroo.Charts.Core", "Bins, moving average, regression, density, quantiles, waterfall and downsampling, as functions over your rows."),
                            new("ChartScene", "Klyroo.Charts.Core", "The laid-out chart, with its description and its data table."),
                            new("ChartSvg", "Klyroo.Charts.Core", "Writes a scene to a standalone SVG file."),
                            new("KlyPlot", "Klyroo.Charts", "The Blazor component.")
                        ])
                ],
                ApiTypes: [typeof(KlyPlot)]),
        ]);
}
