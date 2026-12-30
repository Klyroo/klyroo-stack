using System.Globalization;
using Klyroo.Dashboard;
using Klyroo.Display;
using Klyroo.Form;
using Klyroo.Query;
using Klyroo.Spreadsheet;
using Klyroo.Stack;

// The core libraries of Klyroo in a console app: no Blazor, no browser, and a native executable with `dotnet publish`.
// Each part stands alone: keep the ones you need and delete the others.

// 1. Klyroo.Query: a schema says what a request may search and sort, then runs it over rows in memory (or an IQueryable).
Item[] items = [new(1, "Keyboard", 120m), new(2, "Monitor", 350m), new(3, "Mouse", 45m)];
var schema = DataListSchema.For<Item>(s => s
    .RowKey(i => i.Id)
    .Search(i => i.Name)
    .Field(i => i.Price, f => f.Key("price").Sortable()));
var page = schema.ExecuteInMemory(items, new DataListRequest(
    DataListPaging.Offset.ForPage(1, 10), [new DataListSort("price", Descending: true)], DataListFilterGroup.Empty));
Console.WriteLine($"Query: {page.TotalCount} items, the most expensive is {page.Items[0].Name}");

// 2. Klyroo.Spreadsheet: a file read into typed rows. A row that breaks a rule is kept apart with its reason.
var importer = new SpreadsheetImporter<ItemRow>(SpreadsheetSchema.For<ItemRow>(s =>
{
    s.Key = "items";
    s.Column(r => r.Name, c => c.Label("Name").Required());
    s.Column(r => r.Price, c => c.Label("Price").Rule(SpreadsheetRule.Min(0m)));
}));
importer.LoadText("Name,Price\nLamp,30\nCable,-5", "items.csv");
Console.WriteLine($"Spreadsheet: {importer.ImportableRows.Count} row to import, {importer.InvalidRows.Count} refused ({importer.InvalidRows[0].Issues[0].Message})");

// 3. Klyroo.Display: what a file is, from its MIME type or its name.
Console.WriteLine($"Display: report.pdf is a {FilePreviewService.DetectKind("report.pdf")} file");

// 4. Klyroo.Form: the values, the rules and the submit of a form, without the form.
var formSchema = FormSchema.For<Config>(s => s.Field(c => c.Organization, f => f.Required().MaxLength(40)));
using var form = new FormController<Config>(formSchema);
var savedEmpty = await form.SubmitAsync((_, _) => Task.FromResult(true));
form.Set(formSchema.Field(c => c.Organization), "Klyroo");
var savedFilled = await form.SubmitAsync((_, _) => Task.FromResult(true));
Console.WriteLine($"Form: an empty organization is {(savedEmpty ? "saved" : "refused")}, a filled one is {(savedFilled ? "saved" : "refused")}");

// 5. Klyroo.Dashboard: the numbers as a dashboard shows them.
Console.WriteLine($"Dashboard: {DashboardFormat.Format(125_000, DashboardFormatPreset.Compact, CultureInfo.InvariantCulture)}");

Console.WriteLine($"Klyroo NativeAOT OK, {KlyrooStackCatalog.Modules.Count} libraries in the catalog");

sealed record Item(int Id, string Name, decimal Price);

sealed class ItemRow
{
    public string Name { get; set; } = "";

    public decimal Price { get; set; }
}

sealed class Config
{
    public string Organization { get; set; } = "";
}
