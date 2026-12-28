using BenchmarkDotNet.Running;
using Klyroo.Stack.Benchmarks;

// `dotnet run -c Release -- --filter '*'` runs every benchmark; `--list flat` lists them; `--sizes` prints the sizes of the
// headless assemblies instead. Every BenchmarkDotNet option works, such as `--job short` or `--inProcess`.
if (args.Contains("--sizes"))
{
    AssemblySizes.Print();
    return;
}

BenchmarkSwitcher.FromAssembly(typeof(QueryBenchmarks).Assembly).Run(args);
