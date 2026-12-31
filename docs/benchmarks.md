# Benchmarks

Measurements of the headless engines and of the searches of the MCP documentation server, produced by the [BenchmarkDotNet](https://benchmarkdotnet.org) project in `benchmarks/Klyroo.Stack.Benchmarks`. They are timings on one machine, meant to show orders of magnitude and to catch regressions, not to compare libraries. Run them yourself before relying on any number.

## Reproduce

The benchmark project is not part of the solution. It references the sibling repositories, so clone them next to this repository first (see [CONTRIBUTING.md](../CONTRIBUTING.md)), then:

```bash
dotnet build benchmarks/Klyroo.Stack.Benchmarks -c Release
# every benchmark, with the default BenchmarkDotNet job (a few minutes)
dotnet benchmarks/Klyroo.Stack.Benchmarks/bin/Release/net11.0/Klyroo.Stack.Benchmarks.dll --filter '*'
# one class, with a short job in the same process: a quick check, not a measurement
dotnet benchmarks/Klyroo.Stack.Benchmarks/bin/Release/net11.0/Klyroo.Stack.Benchmarks.dll --filter '*McpSearch*' --job short --inProcess
# the sizes of the .Core assemblies (the table at the end of this page)
dotnet benchmarks/Klyroo.Stack.Benchmarks/bin/Release/net11.0/Klyroo.Stack.Benchmarks.dll --sizes
```

`--list flat` lists the benchmarks. Every class has the memory diagnoser, so the reports give the bytes allocated per operation next to the mean time and its error. BenchmarkDotNet writes its reports (Markdown, HTML and CSV) to `BenchmarkDotNet.Artifacts` in the current folder, or to the folder given with `--artifacts`.

| Class | What it measures |
| :--- | :--- |
| `QueryBenchmarks` | Klyroo.Query in memory: 100,000 rows, a filter, a sort and the facets of one field. |
| `QueryShapeBenchmarks` | Klyroo.Query in memory, one cost at a time over 100,000 rows: a sort by a number and by a text, a search, two facets, a cursor page. |
| `QueryStateBenchmarks` | The state of a list to and from the query string. |
| `SqliteBenchmarks` | Klyroo.Query on EF Core SQLite, 50,000 rows: offset paging at page 999 (the baseline) against a keyset cursor from row 49,900. |
| `SpreadsheetBenchmarks` | Klyroo.Spreadsheet: 10,000 CSV rows, parse, header normalization, rules and duplicate check. |
| `TableAndDisplayBenchmarks` | Klyroo.Table `BuildTree` on 2,020 nodes, and Klyroo.Display `FilePreviewService.ParseCsv` on 10,000 rows capped at 1,000. |
| `ExportBenchmarks` | Klyroo.Table: 10,000 rows of 6 cells to CSV and to XLSX. |
| `DisplayBenchmarks` | Klyroo.Display: 70 KB of C# split into tokens and highlighted, and 75 KB of HTML sanitized. |
| `DashboardBenchmarks` | Klyroo.Dashboard: 100,000 points reduced to 500 for a chart. |
| `FormBenchmarks` | Klyroo.Form on 12 fields: the schema, opening the form, one keystroke, validation, the model. |
| `RenderBenchmarks` | Components rendered to HTML by `HtmlRenderer`: 200 buttons, a `KlyTable` of 1,000 rows, a `KlyDataList` page of 100 rows, a `KlyCodeBlock` of 100 lines, a `KlyDashboardChart` of 365 points. |
| `McpSearchBenchmarks` | `DocsService.SearchComponents` and `SearchDocumentation` over the embedded documentation bundle, for three queries, and `SearchDocumentation` with a 1.4 MB query, which the server clips to 200 characters and must answer about as fast as a short one. |

## Results

### In-memory queries and the chart

Measured on 2026-12-29 with .NET 11 (SDK 11.0.101, X64, Release) on Linux, Intel Core i7-1165G7, before and after `ExecuteInMemory` stopped sorting every row to give one page, and `KlyChart` stopped formatting each value three times. Both versions ran one after the other on the same machine, with `--inProcess --warmupCount 15 --iterationCount 10 --iterationTime 200`. The queries read 100,000 rows.

| Scenario | Mean before | Mean after | Allocated before | Allocated after |
| :--- | ---: | ---: | ---: | ---: |
| Filter, sort and facets | 16.21 ms | 4.13 ms | 6.87 MB | 385 KB |
| Sort by a number, first page | 20.40 ms | 3.54 ms | 8,207 KB | 2.8 KB |
| Sort by a text, first page | 25.95 ms | 11.09 ms | 5,083 KB | 3.8 KB |
| Two facets, no filter | 51.49 ms | 13.37 ms | 20,712 KB | 6.2 KB |
| Cursor, second page | 50.55 ms | 5.54 ms | 8,995 KB | 5.5 KB |
| Search in two text fields | 12.09 ms | 12.23 ms | 10.2 KB | 2.1 KB |
| `KlyDashboardChart`, a line of 365 points | 4.15 ms | 3.07 ms | 2,542 KB | 2,296 KB |

The search did not change: over eight runs of each version in turn, the means were 11.6 ms and 12.2 ms, closer than two runs of the same version. A page deep in the list (when the rows up to its end are more than an eighth of the list) is still found by a sort.

### The other scenarios

These numbers come from the program that preceded the BenchmarkDotNet project, a Stopwatch loop over the same scenarios and the same data. The first row is the query before the change above. Measured on 2026-11-29 with .NET 11.0.0 (X64, Release) on Linux. Each scenario runs once as a warm-up, then 5 to 25 times, reporting median time and allocations. Other hardware and other runs give different numbers; the sub-millisecond rows vary by a factor of two between runs, so read the spreadsheet row against the comparison below rather than against another machine.

| Scenario | Median time | Allocated |
| :--- | ---: | ---: |
| Klyroo.Query in memory: 100,000 rows, filter, sort and 5 facets | 10.42 ms | 7,035 KB |
| Klyroo.Query on EF Core SQLite: 50,000 rows, offset paging at page 999 | 0.55 ms | 32 KB |
| Klyroo.Query on EF Core SQLite: 50,000 rows, keyset cursor from row 49,900 | 0.33 ms | 56 KB |
| Klyroo.Spreadsheet: 10,000 CSV rows, parse, header normalization, rules and duplicate check | 20.91 ms | 12,373 KB |
| Klyroo.Table: `BuildTree` on 2,020 nodes, 3 levels | 0.46 ms | 568 KB |
| Klyroo.Display: `FilePreviewService.ParseCsv`, 10,000-row input capped at 1,000 rows | 0.24 ms | 297 KB |

The two SQLite rows are single queries on an in-memory database that finish in well under a millisecond. Sub-millisecond timings fluctuate with OS scheduling, so treat them as order-of-magnitude checks rather than strict speed-up claims.

### The spreadsheet scenario and the typed columns

When the spreadsheet importer moved to typed rows, this scenario got slower, and it was profiled with `dotnet-trace`. A typed number column read each cell three times: a regular expression to check its shape, a split of the text into sign, digits and exponent to know whether it was a number, and a second split plus a read back through the text of the decimal to prove that no digit had been rounded. Each pass allocated, and the decimal was formatted twice. The importer now cleans the cell into a stack buffer, checks its shape with a scan that gives the same answers as the old patterns, splits it once without allocating, reads it into the property type, and reads a decimal back only when its text has more than 28 digits. The parsed values of a row also travel in an array in column order instead of a dictionary, so building the typed row and finding the row key no longer hash a string per column. The row is still built at load, so an exception of the host still becomes a row issue.

The three versions measured back to back on the same machine, ten interleaved runs of this program, median time and allocation of the spreadsheet scenario:

| Version | Median time | Allocated |
| :--- | ---: | ---: |
| Before the typed libraries (untyped rows) | 36.70 ms | 14,226 KB |
| Typed libraries, before the fix | 52.08 ms | 17,598 KB |
| Typed libraries, after the fix | 27.27 ms | 12,373 KB |

The typed read is now 0.74 times the time of the untyped one, and allocates 13 percent less. The absolute times of this table are higher than the ones above because the three versions ran in turn while other work shared the machine.

## Assembly size

Size of the compiled `.Core` assemblies in the benchmark output folder (Release IL, before trimming and compression), now and with the libraries before the typing work, both built the same day:

| Assembly | Before typing | .NET 11.0.0 |
| :--- | ---: | ---: |
| `Klyroo.Agent.Core.dll` | 33.5 KB | 69.0 KB |
| `Klyroo.Dashboard.Core.dll` | 82.5 KB | 139.0 KB |
| `Klyroo.Display.Core.dll` | 67.5 KB | 75.0 KB |
| `Klyroo.Form.Core.dll` | 125.0 KB | 300.5 KB |
| `Klyroo.Query.Core.dll` | 242.5 KB | 249.5 KB |
| `Klyroo.Spreadsheet.Core.dll` | 179.0 KB | 217.0 KB |
| `Klyroo.Stack.Core.dll` | 23.0 KB | 27.5 KB |
| `Klyroo.Table.Core.dll` | 24.5 KB | 198.5 KB |
| Total, 8 assemblies | 777.5 KB | 1,276.0 KB |

`Klyroo.Guides.Core.dll` came after this table and is 53.5 KB. `Klyroo.Charts.Core.dll` (272.0 KB) and `Klyroo.DB.Core.dll` (168.5 KB) came later still. On 2026-12-31 the ten `.Core` engines, without `Klyroo.Stack.Core.dll`, were 1,959.0 KB together (Release, .NET 11).

The sizes change with every build of the sibling repositories. The growth is three assemblies: `Klyroo.Form.Core` (the typed schema, the codecs and the Dynamic mode next to the engine), `Klyroo.Spreadsheet.Core` (the typed columns and builders) and `Klyroo.Agent.Core` (the typed records of the bridge). Intermediate language is only a third of it. The rest is metadata: `Klyroo.Form.Core` went from 825 to about 2,300 methods, and about 1,400 of them are under 20 bytes of IL, which are property accessors, constructors and the members the compiler writes for records. Public records and properties are the typed API, so they stay. Eight internal helper types that nothing compares or prints (seven that were records, and the new number reader) are plain types, which saved about 10 KB and paid for the new reading of number cells, so the total went from 1,038.5 KB when the typed libraries were first measured to 1,032.5 KB. The rest of the growth is new code: the dead internal code the assemblies still hold is at most about 8 KB of IL.
