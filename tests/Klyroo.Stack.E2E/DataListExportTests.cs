using System.IO.Compression;
using System.Xml.Linq;

namespace Klyroo.Stack.E2E;

/// <summary>
/// Column groups and the export of a data list on <c>/components/data-list-export</c>: a header of several rows (colspan, rowspan, scope, headers) in every render
/// mode, the columns kept in the order of the markup around a group, and a real <c>.xlsx</c> file (typed cells, the groups as header rows, frozen header, filter)
/// next to the CSV.
/// </summary>
public class DataListExportTests(PlaygroundServer server) : PlaygroundTest(server)
{
    private const string Slug = "data-list-export";
    private static readonly XNamespace Sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private ILocator Groups => Page.GetByTestId("list-column-groups");
    private ILocator Export => Page.GetByTestId("list-export");

    private static Task<string[]> HeaderRow(ILocator list, int row) =>
        list.Locator("thead tr").Nth(row).EvaluateAsync<string[]>("r => [...r.cells].map(c => c.textContent.trim())");

    [Theory]
    [MemberData(nameof(AllModes))]
    public async Task Groups_are_header_rows_that_span_their_columns_and_every_cell_names_its_headers(string mode)
    {
        await Open(mode, Slug);

        await Assertions.Expect(Groups.Locator("thead tr")).ToHaveCountAsync(3);
        Assert.Equal(["Customer", "Delivery", "Amounts"], await HeaderRow(Groups, 0));
        Assert.Equal(["City", "Country", "Net", "Tax"], await HeaderRow(Groups, 1));
        Assert.Equal(["Rate", "Amount"], await HeaderRow(Groups, 2));

        var customer = Groups.Locator("thead th", new() { HasText = "Customer" });
        await Assertions.Expect(customer).ToHaveAttributeAsync("rowspan", "3");
        await Assertions.Expect(customer).ToHaveAttributeAsync("scope", "col");
        var amounts = Groups.Locator("thead th[data-slot=column-group]", new() { HasText = "Amounts" });
        await Assertions.Expect(amounts).ToHaveAttributeAsync("colspan", "3");
        await Assertions.Expect(amounts).ToHaveAttributeAsync("scope", "colgroup");
        var tax = Groups.Locator("thead th[data-slot=column-group]", new() { HasText = "Tax" });
        await Assertions.Expect(tax).ToHaveAttributeAsync("colspan", "2");
        await Assertions.Expect(Groups.Locator("thead th", new() { HasText = "Net" })).ToHaveAttributeAsync("rowspan", "2");

        // The tax amount of the first order is read "Amounts, Tax, Amount": its cell names the two groups and its column.
        var ids = await Groups.Locator("thead th").EvaluateAllAsync<Dictionary<string, string>>(
            "ths => Object.fromEntries(ths.map(th => [th.textContent.trim(), th.id]))");
        var cell = Groups.Locator("tbody tr").First.Locator("td").Nth(5);
        await Assertions.Expect(cell).ToHaveAttributeAsync("headers", $"{ids["Amounts"]} {ids["Tax"]} {ids["Amount"]}");
        await Assertions.Expect(Groups.Locator("tbody tr").First.Locator("td").First).ToHaveAttributeAsync("headers", ids["Customer"]);

        // A column placed after a group in the markup stays after it.
        Assert.Equal(["No.", "Customer", "Amounts", "Placed", "Paid"], await HeaderRow(Export, 0));
        Assert.Equal(["Net", "VAT"], await HeaderRow(Export, 1));
        if (mode == "ssr") await AssertNoAccessibilityViolations();
    }

    private async Task<byte[]> Download(string format, string scope, string expectedName)
    {
        await Export.GetByRole(AriaRole.Button, new() { Name = format }).ClickAsync();
        var item = Page.GetByRole(AriaRole.Menuitem, new() { Name = scope });
        var download = await Page.RunAndWaitForDownloadAsync(() => item.ClickAsync());
        Assert.Equal(expectedName, download.SuggestedFilename);
        return await File.ReadAllBytesAsync(await download.PathAsync(), TestContext.Current.CancellationToken);
    }

    private static XDocument Part(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        Assert.True(entry is not null, $"the workbook has {name}");
        using var reader = new StreamReader(entry.Open());
        return XDocument.Parse(reader.ReadToEnd());
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task Excel_exports_every_result_as_a_workbook_with_typed_cells_and_the_groups_as_header_rows(string mode)
    {
        await Open(mode, Slug);

        var bytes = await Download("Excel", "All results (12)", "orders.xlsx");

        // A zip (PK) with the parts Excel needs.
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        using var zip = new ZipArchive(new MemoryStream(bytes));
        var types = Part(zip, "[Content_Types].xml").ToString();
        Assert.Contains("spreadsheetml.sheet.main+xml", types);
        Assert.NotNull(zip.GetEntry("_rels/.rels"));
        var workbook = Part(zip, "xl/workbook.xml");
        Assert.Equal("Orders", workbook.Descendants(Sheet + "sheet").Single().Attribute("name")!.Value);

        var sheet = Part(zip, "xl/worksheets/sheet1.xml");
        var cells = sheet.Descendants(Sheet + "c").ToDictionary(c => c.Attribute("r")!.Value);
        string Text(string r) => cells[r].Descendants(Sheet + "t").Single().Value;
        string Value(string r) => cells[r].Element(Sheet + "v")!.Value;

        // Two header rows: the group over its columns, merged; a column outside it spans both rows.
        Assert.Equal(["No.", "Customer", "Amounts", "Placed", "Paid"], new[] { "A1", "B1", "C1", "E1", "F1" }.Select(Text));
        Assert.Equal(["Net", "VAT"], new[] { "C2", "D2" }.Select(Text));
        var merges = sheet.Descendants(Sheet + "mergeCell").Select(m => m.Attribute("ref")!.Value).ToList();
        Assert.Contains("C1:D1", merges);
        Assert.Contains("A1:A2", merges);
        Assert.Contains("F1:F2", merges);
        var pane = sheet.Descendants(Sheet + "pane").Single();
        Assert.Equal("2", pane.Attribute("ySplit")!.Value);
        Assert.Equal("frozen", pane.Attribute("state")!.Value);
        Assert.Equal("A2:F14", sheet.Descendants(Sheet + "autoFilter").Single().Attribute("ref")!.Value);

        // Every result, typed: a number, text, a currency amount, a rate, a date (a serial number with a date format) and a yes/no.
        Assert.Equal(14, sheet.Descendants(Sheet + "row").Count());
        Assert.Equal("1001", Value("A3"));
        Assert.Null(cells["A3"].Attribute("t"));
        Assert.Equal("Café Lumière", Text("B3"));
        Assert.Equal("337.5", Value("C3"));
        Assert.Equal("0.055", Value("D3"));
        Assert.Equal("46329", Value("E3"));
        Assert.Equal("b", cells["F3"].Attribute("t")!.Value);
        Assert.Equal("1", Value("F3"));
        Assert.Equal("1012", Value("A14"));

        var styles = Part(zip, "xl/styles.xml");
        var formats = styles.Descendants(Sheet + "numFmt").ToDictionary(f => f.Attribute("numFmtId")!.Value, f => f.Attribute("formatCode")!.Value);
        var xfs = styles.Descendants(Sheet + "cellXfs").Single().Elements(Sheet + "xf").ToList();
        string FormatOf(string r) => formats[xfs[int.Parse(cells[r].Attribute("s")!.Value, System.Globalization.CultureInfo.InvariantCulture)].Attribute("numFmtId")!.Value];
        Assert.Contains("yyyy", FormatOf("E3"));
        Assert.Contains("%", FormatOf("D3"));
        Assert.Contains("#,##0.00", FormatOf("C3"));
        // The header cells are bold.
        var headerFont = int.Parse(xfs[int.Parse(cells["A1"].Attribute("s")!.Value, System.Globalization.CultureInfo.InvariantCulture)].Attribute("fontId")!.Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.NotNull(styles.Descendants(Sheet + "font").ElementAt(headerFont).Element(Sheet + "b"));
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task This_page_exports_the_rows_shown_and_CSV_writes_the_same_columns(string mode)
    {
        await Open(mode, Slug);

        using (var zip = new ZipArchive(new MemoryStream(await Download("Excel", "This page", "orders.xlsx"))))
        {
            // Two header rows and the ten rows of the page.
            Assert.Equal(12, Part(zip, "xl/worksheets/sheet1.xml").Descendants(Sheet + "row").Count());
        }

        var csv = System.Text.Encoding.UTF8.GetString(await Download("CSV", "All results (12)", "orders.csv")).TrimStart('\uFEFF');
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Equal(13, lines.Length);
        Assert.Equal("No.,Customer,Net,VAT,Placed,Paid", lines[0]);
        Assert.StartsWith("1001,Café Lumière,", lines[1]);
    }

    [Fact]
    public async Task A_static_page_has_no_export_menu()
    {
        await Open("ssr", Slug);

        await Assertions.Expect(Export.Locator("tbody tr")).ToHaveCountAsync(10);
        await Assertions.Expect(Export.Locator("[data-slot=export-trigger]")).ToHaveCountAsync(0);
    }

    [Theory]
    [MemberData(nameof(InteractiveModes))]
    public async Task The_export_menu_and_the_grouped_header_have_no_accessibility_violations(string mode)
    {
        await Open(mode, Slug);
        var trigger = Export.GetByRole(AriaRole.Button, new() { Name = "Excel" });
        await trigger.ClickAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(Page.GetByRole(AriaRole.Menuitem, new() { Name = "All results (12)" })).ToBeVisibleAsync();

        await AssertNoAccessibilityViolations();
    }
}
