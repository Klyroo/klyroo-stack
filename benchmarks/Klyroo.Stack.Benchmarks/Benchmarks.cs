using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using Klyroo.Display;
using Klyroo.Query;
using Klyroo.Query.EntityFrameworkCore;
using Klyroo.Spreadsheet;
using Klyroo.Stack.Mcp;
using Klyroo.Table;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Klyroo.Stack.Benchmarks;

/// <summary>Klyroo.Query in memory: 100,000 rows, a filter, a sort and the facets of one field.</summary>
[MemoryDiagnoser]
public class QueryBenchmarks
{
    private Deal[] _deals = [];
    private DataListRequest _request = null!;

    [GlobalSetup]
    public void Setup()
    {
        _deals = Data.Deals(100_000);
        _request = new DataListRequest(
            DataListPaging.Offset.ForPage(1, 50),
            [new DataListSort("amount", Descending: true)],
            DataListFilterGroup.And(
                new FilterRule("active", FilterOperator.Is, new FilterValue.Boolean(true)),
                new FilterRule("amount", FilterOperator.Between, new FilterValue.Range(new FilterValue.Number(50_000m), new FilterValue.Number(200_000m)))),
            facets: [new DataListFacetRequest("region", Mode: FacetMode.ExcludeSelf)]);
    }

    [Benchmark(Description = "InMemory 100k rows: filter, sort, facets")]
    public int FilterSortFacets() => Data.DealSchema.ExecuteInMemory(_deals, _request).Items.Count;
}

/// <summary>Klyroo.Query on EF Core SQLite, 50,000 rows: offset paging at page 999 against a keyset cursor from row 49,900.</summary>
[MemoryDiagnoser]
public class SqliteBenchmarks
{
    private SqliteConnection _connection = null!;
    private BenchDbContext _db = null!;
    private DataListRequest _offset = null!;
    private DataListRequest _cursor = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();
        _db = new BenchDbContext(new DbContextOptionsBuilder<BenchDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
        _db.Deals.AddRange(Data.Deals(50_000));
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        _offset = new DataListRequest(DataListPaging.Offset.ForPage(999, 50), [new DataListSort("id", Descending: false)], DataListFilterGroup.Empty);
        var seed = new DataListRequest(
            new DataListPaging.Cursor(null, Take: 50, Count: false),
            [new DataListSort("id", Descending: false)],
            DataListFilterGroup.And(new FilterRule("id", FilterOperator.Gt, new FilterValue.Number(49_850m))));
        var seedRows = await EfAsyncQueryExecutor.ToListAsync(Data.DealSchema.Apply(_db.Deals.AsNoTracking(), seed).Rows);
        var token = Data.DealSchema.ToResult(seed, seedRows).NextCursor!;
        _cursor = new DataListRequest(new DataListPaging.Cursor(token, Take: 50, Count: false), [new DataListSort("id", Descending: false)], DataListFilterGroup.Empty);
    }

    [GlobalCleanup]
    public async Task Cleanup()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Benchmark(Baseline = true, Description = "SQLite 50k rows: OFFSET, page 999")]
    public async Task<int> DeepOffset() => (await EfAsyncQueryExecutor.ToListAsync(Data.DealSchema.Apply(_db.Deals.AsNoTracking(), _offset).Page)).Count;

    [Benchmark(Description = "SQLite 50k rows: keyset cursor, row 49,900")]
    public async Task<int> KeysetCursor()
    {
        var rows = await EfAsyncQueryExecutor.ToListAsync(Data.DealSchema.Apply(_db.Deals.AsNoTracking(), _cursor).Rows);
        return Data.DealSchema.ToResult(_cursor, rows).Items.Count;
    }
}

/// <summary>Klyroo.Spreadsheet: 10,000 CSV rows, parse, header normalization, rules and duplicate check.</summary>
[MemoryDiagnoser]
public class SpreadsheetBenchmarks
{
    private static readonly SpreadsheetSchema<SheetRow> Schema = SpreadsheetSchema.For<SheetRow>(sheet =>
    {
        sheet.Key = "bench-csv";
        sheet.Duplicates = SpreadsheetDuplicatesPolicy.Error;
        var code = sheet.Column(r => r.Code, c => c.Label("Code").Required());
        sheet.Column(r => r.Email, c => c.Label("Email").Required().Rule(SpreadsheetRule.Email()));
        sheet.Column(r => r.Amount, c => c.Label("Amount").Required().DecimalSeparator(',').Rule(SpreadsheetRule.Min(0m)));
        sheet.RowKey(code);
    });

    private string _csv = "";

    [GlobalSetup]
    public void Setup() => _csv = Data.Csv(10_000);

    [Benchmark(Description = "Spreadsheet 10k CSV rows: load and validate")]
    public int LoadText()
    {
        var importer = new SpreadsheetImporter<SheetRow>(Schema);
        importer.LoadText(_csv, "bench.csv");
        return importer.ImportableRows.Count;
    }
}

/// <summary>Klyroo.Table and Klyroo.Display: a 2,020-node tree and the CSV preview parser.</summary>
[MemoryDiagnoser]
public class TableAndDisplayBenchmarks
{
    private static readonly DataListSchema<TreeItem> TreeSchema = DataListSchema.For<TreeItem>(s => s.RowKey(x => x.Id).RowLabel(x => x.Name));
    private readonly DataListTree<TreeItem> _tree = new() { Children = x => x.Children, DefaultExpandedDepth = 3 };
    private List<TreeItem> _roots = [];
    private string _csv = "";

    [GlobalSetup]
    public void Setup()
    {
        _roots = Data.Tree();
        _csv = Data.Csv(10_000);
    }

    [Benchmark(Description = "Table BuildTree: 2,020 nodes, 3 levels")]
    public int BuildTree() => _tree.BuildTree(_roots, TreeSchema).Item2.Count;

    [Benchmark(Description = "Display ParseCsv: 10k rows, 1k preview")]
    public int ParseCsv() => FilePreviewService.ParseCsv(_csv, "bench.csv", maxRows: 1000).Rows.Count;
}

/// <summary>The searches of the MCP documentation server, over the embedded documentation bundle.</summary>
[MemoryDiagnoser]
public class McpSearchBenchmarks
{
    private DocsService _docs = null!;
    private string _huge = "";

    [Params("modal", "date picker for a form", "theming dark mode tokens")]
    public string Query { get; set; } = "";

    [GlobalSetup]
    public void Setup()
    {
        _docs = new DocsService(DocsBundleLoader.Embedded);
        // Builds the word sets once, as the first search of a running server does.
        _docs.SearchComponents("warmup");
        _docs.SearchDocumentation("warmup");
        _huge = "theming " + string.Join(' ', Enumerable.Range(0, 200_000).Select(i => "w" + i));
    }

    [Benchmark(Description = "SearchComponents")]
    public int SearchComponents() => _docs.SearchComponents(Query, null, 10).Count;

    [Benchmark(Description = "SearchDocumentation")]
    public int SearchDocumentation() => _docs.SearchDocumentation(Query, null, 8).Count;

    // A request of 1.4 MB to the public endpoint: clipped to 200 characters, it must cost about as much as a short query.
    [Benchmark(Description = "SearchDocumentation, 1.4 MB query")]
    public int SearchDocumentationHuge() => _docs.SearchDocumentation(_huge, null, 8).Count;
}

/// <summary>Prints the sizes of the headless assemblies next to the program (Release IL, before trimming and compression).</summary>
public static class AssemblySizes
{
    public static void Print()
    {
        // Klyroo.Stack.Mcp.Core, referenced for the search benchmarks, is the documentation server and its embedded bundle,
        // not a headless engine.
        var dlls = Directory.EnumerateFiles(AppContext.BaseDirectory, "Klyroo.*.Core.dll")
            .Where(f => Path.GetFileName(f) != "Klyroo.Stack.Mcp.Core.dll")
            .Order()
            .ToList();
        Console.WriteLine("| Assembly | Size (KB) |");
        Console.WriteLine("| :--- | ---: |");
        foreach (var dll in dlls) Console.WriteLine($"| `{Path.GetFileName(dll)}` | {new FileInfo(dll).Length / 1024.0:F1} |");
        Console.WriteLine($"| Total, {dlls.Count} assemblies | {dlls.Sum(f => new FileInfo(f).Length) / 1024.0:F1} |");
    }
}

internal static class Data
{
    private static readonly string[] Regions = ["EU", "US", "APAC", "LATAM", "MEA"];

    public static readonly DataListSchema<Deal> DealSchema = DataListSchema.For<Deal>(s => s
        .RowKey(d => d.Id)
        .RowLabel(d => d.Name)
        .Search(d => d.Name, d => d.Region)
        .Field(d => d.Id, f => f.Key("id").Sortable())
        .Field(d => d.Region, f => f.Key("region").Sortable().Filter(DataListFilter.Option().WithFacets()))
        .Field(d => d.Amount, f => f.Key("amount").Sortable().Filter(DataListFilter.Number(min: 0)))
        .Field(d => d.Active, f => f.Key("active").Filter(DataListFilter.Boolean()))
        .DefaultSort(d => d.Id)
        .MaxPageSize(100));

    /// <summary>The fields of <see cref="DealSchema"/> and a sortable name, for the benchmarks that measure one cost at a time.</summary>
    public static readonly DataListSchema<Deal> ShapeSchema = DataListSchema.For<Deal>(s => s
        .RowKey(d => d.Id)
        .RowLabel(d => d.Name)
        .Search(d => d.Name, d => d.Region)
        .Field(d => d.Name, f => f.Key("name").Sortable())
        .Field(d => d.Region, f => f.Key("region").Sortable().Filter(DataListFilter.Option().WithFacets()))
        .Field(d => d.Amount, f => f.Key("amount").Sortable().Filter(DataListFilter.Number(min: 0)))
        .Field(d => d.Active, f => f.Key("active").Filter(DataListFilter.Boolean()))
        .DefaultSort(d => d.Id)
        .MaxPageSize(100));

    /// <summary>The same fields with a page of 100 rows, for the rendering of a list.</summary>
    public static readonly DataListSchema<Deal> ListSchema = DataListSchema.For<Deal>(s => s
        .RowKey(d => d.Id)
        .RowLabel(d => d.Name)
        .Search(d => d.Name)
        .Field(d => d.Name, f => f.Key("name").Sortable())
        .Field(d => d.Region, f => f.Key("region").Sortable())
        .Field(d => d.Amount, f => f.Key("amount").Sortable())
        .Field(d => d.Active, f => f.Key("active"))
        .DefaultPageSize(100)
        .MaxPageSize(100));

    public static Deal[] Deals(int count) =>
        [.. Enumerable.Range(1, count).Select(i => new Deal(i, $"Account-{i:D6}", Regions[i % Regions.Length], (i * 37 % 250_000) + 1_000m, i % 5 != 0))];

    public static string Csv(int rows)
    {
        var csv = new StringBuilder(rows * 60);
        csv.AppendLine("Code;Émail;Amount");
        for (var i = 1; i <= rows; i++)
        {
            var amount = (i * 1.25).ToString("F2", CultureInfo.InvariantCulture).Replace('.', ',');
            csv.Append(CultureInfo.InvariantCulture, $"SKU-{i:D6};user{i}@klyroo.dev;{amount}\n");
        }
        return csv.ToString();
    }

    public static List<TreeItem> Tree()
    {
        var id = 1;
        var roots = new List<TreeItem>();
        for (var r = 0; r < 20; r++)
        {
            var branches = new List<TreeItem>();
            for (var b = 0; b < 10; b++)
            {
                var leaves = new List<TreeItem>();
                for (var l = 0; l < 9; l++) leaves.Add(new TreeItem(id++, $"Leaf-{id}"));
                branches.Add(new TreeItem(id++, $"Branch-{id}", leaves));
            }
            roots.Add(new TreeItem(id++, $"Root-{id}", branches));
        }
        return roots;
    }
}

public sealed class Deal
{
    public Deal()
    {
    }

    public Deal(int id, string name, string region, decimal amount, bool active)
    {
        Id = id;
        Name = name;
        Region = region;
        Amount = amount;
        Active = active;
    }

    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Region { get; set; } = "";

    public decimal Amount { get; set; }

    public bool Active { get; set; }
}

public sealed class BenchDbContext(DbContextOptions<BenchDbContext> options) : DbContext(options)
{
    public DbSet<Deal> Deals => Set<Deal>();
}

public sealed record TreeItem(int Id, string Name, IReadOnlyList<TreeItem>? Children = null);

public sealed class SheetRow
{
    public string Code { get; set; } = "";

    public string Email { get; set; } = "";

    public decimal Amount { get; set; }
}
