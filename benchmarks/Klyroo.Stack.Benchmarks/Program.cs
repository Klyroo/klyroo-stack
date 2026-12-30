using BenchmarkDotNet.Running;
using Klyroo.Stack.Benchmarks;

// `dotnet run -c Release -- --filter '*'` runs every benchmark; `--list flat` lists them; `--sizes` prints the sizes of the
// headless assemblies instead. Every BenchmarkDotNet option works, such as `--job short` or `--inProcess`.
// Exits with 1 when a benchmark fails, so CI can run them all once with `--job dry`.
if (args.Contains("--sizes"))
{
    AssemblySizes.Print();
    return 0;
}

var summaries = BenchmarkSwitcher.FromAssembly(typeof(QueryBenchmarks).Assembly).Run(args);
return summaries.Any(summary => summary.HasCriticalValidationErrors || summary.Reports.Any(report => !report.Success)) ? 1 : 0;
