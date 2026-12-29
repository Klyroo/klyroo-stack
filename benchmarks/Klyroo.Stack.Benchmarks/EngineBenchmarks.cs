using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using Klyroo.Dashboard;
using Klyroo.Display;
using Klyroo.Form;
using Klyroo.Query;
using Klyroo.Table;

namespace Klyroo.Stack.Benchmarks;

/// <summary>Klyroo.Query in memory, one cost at a time, over 100,000 rows: what a list does for each kind of click.</summary>
[MemoryDiagnoser]
public class QueryShapeBenchmarks
{
    private Deal[] _deals = [];
    private DataListRequest _firstPage = null!;
    private DataListRequest _textSort = null!;
    private DataListRequest _search = null!;
    private DataListRequest _facets = null!;
    private DataListRequest _cursor = null!;

    [GlobalSetup]
    public void Setup()
    {
        _deals = Data.Deals(100_000);
        // Rows of a real table do not arrive sorted.
        new Random(42).Shuffle(_deals);
        var page = DataListPaging.Offset.ForPage(1, 50);
        _firstPage = new DataListRequest(page, [new DataListSort("amount", Descending: true)], DataListFilterGroup.Empty);
        _textSort = new DataListRequest(page, [new DataListSort("name", Descending: false)], DataListFilterGroup.Empty);
        _search = new DataListRequest(page, [], DataListFilterGroup.Empty, new DataListSearch("account-0999"));
        _facets = new DataListRequest(page, [], DataListFilterGroup.Empty, facets: [new DataListFacetRequest("region"), new DataListFacetRequest("active")]);
        var seed = new DataListRequest(new DataListPaging.Cursor(null, Take: 50, Count: false), [new DataListSort("amount", Descending: true)], DataListFilterGroup.Empty);
        var token = Data.ShapeSchema.ExecuteInMemory(_deals, seed).NextCursor!;
        _cursor = new DataListRequest(new DataListPaging.Cursor(token, Take: 50, Count: false), [new DataListSort("amount", Descending: true)], DataListFilterGroup.Empty);
    }

    [Benchmark(Description = "Sort by number, first page")]
    public int NumberSort() => Data.ShapeSchema.ExecuteInMemory(_deals, _firstPage).Items.Count;

    [Benchmark(Description = "Sort by text, first page")]
    public int TextSort() => Data.ShapeSchema.ExecuteInMemory(_deals, _textSort).Items.Count;

    [Benchmark(Description = "Search two text fields")]
    public int Search() => Data.ShapeSchema.ExecuteInMemory(_deals, _search).Items.Count;

    [Benchmark(Description = "Two facets, no filter")]
    public int Facets() => Data.ShapeSchema.ExecuteInMemory(_deals, _facets).Facets!.Count;

    [Benchmark(Description = "Cursor, second page")]
    public int Cursor() => Data.ShapeSchema.ExecuteInMemory(_deals, _cursor).Items.Count;
}

/// <summary>The state of a list to and from the query string, which runs on every navigation.</summary>
[MemoryDiagnoser]
public class QueryStateBenchmarks
{
    private DataListState _state = null!;
    private KeyValuePair<string, string?>[] _query = [];

    [GlobalSetup]
    public void Setup()
    {
        _query = [new("sort", "-amount"), new("region", "EU,US"), new("amount.between", "50000..200000"), new("active", "true"), new("q", "acc"), new("page", "7")];
        _state = DataListStateQuery.FromQuery(_query, Data.DealSchema);
    }

    [Benchmark(Description = "State from the query string")]
    public DataListState FromQuery() => DataListStateQuery.FromQuery(_query, Data.DealSchema);

    [Benchmark(Description = "State to the query string")]
    public int ToQuery() => DataListStateQuery.ToQuery(_state, Data.DealSchema).Count;
}

/// <summary>The exports of Klyroo.Table: 10,000 rows of 6 cells.</summary>
[MemoryDiagnoser]
public class ExportBenchmarks
{
    private static readonly string[] Header = ["Id", "Name", "Region", "Amount", "Active", "Note"];
    private static readonly DataListXlsxColumn[] Columns = [.. Header.Select(h => new DataListXlsxColumn(h))];
    private DataListCsvCell[][] _csv = [];
    private DataListCellValue[][] _xlsx = [];

    [GlobalSetup]
    public void Setup()
    {
        var deals = Data.Deals(10_000);
        _csv = [.. deals.Select(d => new DataListCsvCell[]
        {
            new(d.Id.ToString(CultureInfo.InvariantCulture), true), d.Name, d.Region, new(d.Amount.ToString(CultureInfo.InvariantCulture), true),
            d.Active ? "true" : "false", d.Id % 10 == 0 ? "He said \"yes\", then left" : "",
        })];
        _xlsx = [.. deals.Select(d => new[]
        {
            DataListCellValue.FromNumber(d.Id), DataListCellValue.FromText(d.Name), DataListCellValue.FromText(d.Region), DataListCellValue.FromNumber((double)d.Amount),
            DataListCellValue.FromBoolean(d.Active), DataListCellValue.FromText(d.Id % 10 == 0 ? "He said \"yes\", then left" : ""),
        })];
    }

    [Benchmark(Description = "CSV, 10k rows")]
    public int Csv() => DataListCsv.Write(Header, _csv, new DataListCsvOptions { Culture = CultureInfo.InvariantCulture }).Length;

    [Benchmark(Description = "XLSX, 10k rows")]
    public long Xlsx()
    {
        using var stream = new MemoryStream();
        DataListXlsx.Write(stream, Columns, _xlsx, new DataListXlsxOptions { Culture = CultureInfo.InvariantCulture });
        return stream.Length;
    }
}

/// <summary>The text engines of Klyroo.Display.</summary>
[MemoryDiagnoser]
public class DisplayBenchmarks
{
    private string _code = "";
    private string _html = "";

    [GlobalSetup]
    public void Setup()
    {
        const string sample = """
            /// <summary>Adds two numbers.</summary>
            public static async Task<int> AddAsync(int left, int right, CancellationToken token = default)
            {
                // a comment about the work
                var text = $"{left} + {right} = {left + right:N2}";
                if (left > 0x1F && right != 1_000) await Task.Delay(TimeSpan.FromSeconds(1.5), token);
                return left + right;
            }

            """;
        _code = new StringBuilder().Insert(0, sample, 150).ToString();
        const string markup = "<h2 id=\"a\">Title</h2><p class=\"x\">Some <strong>bold</strong> text &amp; a <a href=\"https://klyroo.xyz\" onclick=\"x()\">link</a>.</p><ul><li>One</li><li>Two</li></ul>";
        _html = new StringBuilder().Insert(0, markup, 400).ToString();
    }

    [Benchmark(Description = "Tokenize C#, 70 KB")]
    public int Tokenize() => CodeHighlighter.Tokenize(_code, CodeLanguage.CSharp).Count;

    [Benchmark(Description = "Highlight C# to HTML, 70 KB")]
    public int Highlight() => CodeHighlighter.Highlight(_code, CodeLanguage.CSharp).Length;

    [Benchmark(Description = "Sanitize HTML, 75 KB")]
    public int Sanitize() => MarkdownHtmlSanitizer.Sanitize(_html).Length;
}

/// <summary>The reduction of a long chart series.</summary>
[MemoryDiagnoser]
public class DashboardBenchmarks
{
    private double[] _values = [];

    [GlobalSetup]
    public void Setup()
    {
        var random = new Random(42);
        _values = [.. Enumerable.Range(0, 100_000).Select(i => Math.Sin(i / 500.0) * 100 + random.NextDouble() * 10)];
    }

    [Benchmark(Description = "LTTB, 100k points to 500")]
    public int Sampling() => DashboardSampling.LargestTriangleThreeBuckets(_values, 500).Count;
}

/// <summary>The form engine on a form of 12 fields: what one keystroke, one submit and one page load cost.</summary>
[MemoryDiagnoser]
public class FormBenchmarks
{
    private static readonly FormSchema<Profile> Schema = Build();
    private FormController<Profile> _form = null!;
    private FormField<Profile, string> _name = null!;
    private int _turn;

    private static FormSchema<Profile> Build() => FormSchema.For<Profile>(s =>
    {
        s.FormKey = "bench";
        s.Field(m => m.Name, f => f.Required());
        s.Field(m => m.Email, f => f.Required());
        s.Field(m => m.City, f => f.Required());
        s.Field(m => m.Street);
        s.Field(m => m.Zip);
        s.Field(m => m.Phone);
        s.Field(m => m.Company);
        s.Field(m => m.Seats, f => f.Range(1, 500));
        s.Field(m => m.Budget);
        s.Field(m => m.Active);
        s.Field(m => m.Start);
        s.Field(m => m.Notes);
    });

    [GlobalSetup]
    public void Setup()
    {
        _form = new FormController<Profile>(Schema, new Profile());
        _name = Schema.Field(m => m.Name);
    }

    [Benchmark(Description = "Build the schema")]
    public string BuildSchema() => Build().FormKey;

    [Benchmark(Description = "Open the form")]
    public bool Open()
    {
        using var form = new FormController<Profile>(Schema, new Profile());
        return form.IsDirty;
    }

    [Benchmark(Description = "One keystroke")]
    public bool Keystroke()
    {
        _form.Set(_name, (_turn++ & 1) == 0 ? "Alice" : "Alicia", markTouched: true);
        return _form.IsDirty;
    }

    [Benchmark(Description = "Validate every field")]
    public bool Validate() => _form.Validate();

    [Benchmark(Description = "Create the model")]
    public string CreateModel() => _form.CreateModel().Name;
}

public sealed class Profile
{
    public string Name { get; set; } = "Alice";

    public string Email { get; set; } = "alice@klyroo.dev";

    public string City { get; set; } = "Paris";

    public string? Street { get; set; }

    public string? Zip { get; set; }

    public string? Phone { get; set; }

    public string? Company { get; set; }

    public int Seats { get; set; } = 12;

    public decimal Budget { get; set; } = 1500m;

    public bool Active { get; set; } = true;

    public DateOnly Start { get; set; } = new(2026, 1, 1);

    public string? Notes { get; set; }
}
