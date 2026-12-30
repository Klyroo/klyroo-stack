using Klyroo.Stack.ApiReference;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Klyroo.Stack.Tests;

/// <summary>
/// The generator on a small assembly compiled for the test, with each construct the libraries use: what it lists, what it
/// leaves out, and how it writes types, defaults and documentation.
/// </summary>
public sealed class ApiReferenceWriterTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.AspNetCore.Components;

        namespace Fixture
        {
            /// <summary>A shape. Read it with <see cref="Shapes.Area(Shape)"/> or <see cref="Square.Side"/>.</summary>
            public abstract record Shape
            {
                /// <summary>A short text for a log.</summary>
                public virtual string Describe() => "shape";
            }

            /// <summary>A square.</summary>
            /// <param name="Side">The length of a side, in <c>cm</c>.</param>
            /// <param name="Label">An optional label.</param>
            public sealed record Square(double Side, string? Label = null) : Shape
            {
                /// <summary>Says it is a square.</summary>
                public override string Describe() => "square";

                /// <summary>A record says its name itself: this one is left out.</summary>
                public override string ToString() => "square";
            }

            /// <summary>Two numbers.</summary>
            public readonly record struct Pair(int First, int Second)
            {
                /// <summary>Left out like the members the compiler writes.</summary>
                public override string ToString() => "pair";
            }

            /// <summary>Helpers for <see cref="Shape"/>.</summary>
            public static class Shapes
            {
                /// <summary>The largest side a square may have.</summary>
                public const double MaxSide = 1000.5;

                /// <summary>The default label.</summary>
                public const string DefaultLabel = "a|b";

                /// <summary>The area of <paramref name="shape"/>.</summary>
                public static double Area(this Shape shape) => 0;

                /// <summary>The area of two shapes.</summary>
                public static double Area(this Shape shape, Shape other) => 0;

                /// <summary>The areas, one per shape.</summary>
                public static IReadOnlyList<double> Areas<TShape>(IEnumerable<TShape> shapes, Func<TShape, double>? weight = null) where TShape : Shape => [];

                /// <summary>Waits.</summary>
                public static Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken = default) => Task.CompletedTask;

                /// <summary>The bounds of a list.</summary>
                public static (int Min, int Max)? Bounds(IReadOnlyList<int> values, Kind kind = Kind.Round) => null;

                /// <summary>Old.</summary>
                [Obsolete("Use Area.")]
                public static double Surface(Shape shape) => 0;

                internal static void Hidden() { }
            }

            /// <summary>A kind of shape.</summary>
            public enum Kind
            {
                /// <summary>Square corners.</summary>
                Square,
                /// <summary>Round corners.</summary>
                Round,
            }

            /// <summary>A box of values.</summary>
            /// <typeparam name="T">The value type.</typeparam>
            public class Box<T> : IDisposable
            {
                /// <summary>Creates a box holding <paramref name="value"/>.</summary>
                public Box(T? value) => Value = value;

                /// <summary>The value, or the default of <typeparamref name="T"/>.</summary>
                public T? Value { get; set; }

                /// <summary>The values by key.</summary>
                public Dictionary<string, List<T>?> ByKey { get; init; } = [];

                /// <summary>A key every box needs.</summary>
                public required string Key { get; init; }

                /// <summary>One value by index.</summary>
                public T this[int index] => Value!;

                /// <summary>Raised when the value changes.</summary>
                public event Action? Changed;

                /// <summary>Puts a value in the box.</summary>
                public void Put(T value) { Value = value; Changed?.Invoke(); }

                /// <summary>Puts two values in the box.</summary>
                public void Put(T first, T second) { }

                /// <inheritdoc />
                public void Dispose() { }

                /// <inheritdoc />
                public override string ToString() => "box";

                /// <summary>Wraps a value.</summary>
                public static implicit operator Box<T>(T value) => new(value) { Key = "" };
            }

            /// <summary>Keeps values.</summary>
            public interface IStore
            {
                /// <summary>Reads a value.</summary>
                string? Get(string key);
            }

            /// <summary>A store in memory.</summary>
            public sealed class MemoryStore : IStore
            {
                /// <inheritdoc />
                public string? Get(string key) => null;
            }

            /// <summary>Formats a value.</summary>
            public delegate string Formatter<in T>(T value);

            /// <summary>A button.</summary>
            public class FixtureButton : ComponentBase, IDisposable
            {
                /// <summary>The text of the button.</summary>
                [Parameter] public string? Label { get; set; }

                /// <summary>Raised on a click.</summary>
                [Parameter] public EventCallback<int> OnClick { get; set; }

                /// <summary>Whether it was clicked.</summary>
                public bool Clicked { get; private set; }

                /// <summary>Clicks the button.</summary>
                public Task ClickAsync() => Task.CompletedTask;

                /// <inheritdoc />
                public override Task SetParametersAsync(ParameterView parameters) => base.SetParametersAsync(parameters);

                /// <summary>Releases the button.</summary>
                public void Dispose() { }
            }

            /// <summary>A button with an icon.</summary>
            public sealed class FixtureIconButton : FixtureButton
            {
                /// <summary>The icon.</summary>
                [Parameter] public string Icon { get; set; } = "";
            }

            /// <summary>Public for generated code only.</summary>
            [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
            public static class Plumbing
            {
                /// <summary>Called by generated code.</summary>
                public static void Register() { }
            }

            /// <summary>What a store can do.</summary>
            public abstract class StoreBase
            {
                /// <summary>Empties the store.</summary>
                public void Clear() { }

                /// <summary>Called by generated code.</summary>
                [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
                public void Attach() { }
            }

            internal sealed class Internal { }
        }

        namespace Fixture.Parts.Internal
        {
            /// <summary>Public for a sibling package only.</summary>
            public sealed class Workings { }
        }
        """;

    private static readonly Lazy<string> Page = new(() => WithFixture((repository, assemblies, load) =>
    {
        var page = ApiReferenceWriter.Render(repository, assemblies);
        Assert.Equal(page, ApiReferenceWriter.Render(repository, load()));
        return page;
    }));

    private static T WithFixture<T>(Func<ApiReferenceRepository, ApiAssemblies, Func<ApiAssemblies>, T> use)
    {
        var directory = Directory.CreateTempSubdirectory("klyroo-api-reference-");
        try
        {
            var references = ApiAssemblies.FrameworkReferences(ApiReferenceGenerator.DefaultFramework).Select(p => MetadataReference.CreateFromFile(p));
            var compilation = CSharpCompilation.Create(
                "Fixture",
                [CSharpSyntaxTree.ParseText(Source, new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose))],
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
            var dll = Path.Combine(directory.FullName, "Fixture.dll");
            using (var pe = File.Create(dll))
            using (var xml = File.Create(Path.ChangeExtension(dll, ".xml")))
            {
                var result = compilation.Emit(pe, xmlDocumentationStream: xml);
                Assert.True(result.Success, string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
            }

            ApiAssemblies Load() => ApiAssemblies.Load([("Fixture", dll)], ApiReferenceGenerator.DefaultFramework);
            return use(new ApiReferenceRepository("klyroo-fixture", "Klyroo.Fixture", ["Fixture"]), Load(), Load);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private static string Section(string type)
    {
        var start = Page.Value.IndexOf($"#### `{type}`\n", StringComparison.Ordinal);
        Assert.True(start >= 0, $"{type} is not in the page.");
        var end = Page.Value.IndexOf("\n#### ", start + 1, StringComparison.Ordinal);
        var next = Page.Value.IndexOf("\n### ", start + 1, StringComparison.Ordinal);
        if (next >= 0 && (end < 0 || next < end)) end = next;
        return end < 0 ? Page.Value[start..] : Page.Value[start..end];
    }

    [Fact]
    public void The_page_has_the_title_the_notice_and_one_section_per_kind_with_its_count()
    {
        Assert.StartsWith(
            "# Klyroo.Fixture API reference\n\n> Generated from the compiled assemblies and their XML documentation. Do not edit by hand.\n\n## Fixture\n\n"
            + "Components (2) · Static classes and extensions (1) · Classes (3) · Records (2) · Structs (1) · Interfaces (1) · Enums (1) · Delegates (1)\n\n### Components\n\n",
            Page.Value);
        Assert.EndsWith("`Fixture` · delegate\n\nFormats a value.\n\n```csharp\ndelegate string Formatter<T>(T value);\n```\n", Page.Value);
        Assert.DoesNotContain("\n\n\n", Page.Value);
    }

    [Fact]
    public void Internal_and_compiler_generated_members_are_left_out()
    {
        Assert.DoesNotContain("Internal", Page.Value);
        Assert.DoesNotContain("Hidden", Page.Value);
        Assert.DoesNotContain("<Clone>", Page.Value);
        Assert.DoesNotContain("EqualityContract", Page.Value);
        Assert.DoesNotContain("PrintMembers", Page.Value);
        Assert.DoesNotContain("Deconstruct", Page.Value);
        Assert.DoesNotContain("op_Equality", Page.Value);
        Assert.DoesNotContain("ToString", Section("Square"));
        Assert.DoesNotContain("ToString", Section("Pair"));
    }

    [Fact]
    public void What_the_source_marks_as_never_browsable_is_left_out()
    {
        Assert.DoesNotContain("Plumbing", Page.Value);
        Assert.DoesNotContain("Workings", Page.Value);
        Assert.Contains("| `Clear()` | `void` | Empties the store. |", Section("StoreBase"));
        Assert.DoesNotContain("Attach", Section("StoreBase"));
    }

    [Fact]
    public void Coverage_lists_the_types_the_pages_do_not_show_and_what_each_one_needs()
    {
        const string Page = """
            A `Shape` is a `Square`, a `Pair` or a `Box`. `FixtureButton` is only named here. `IStore`, `MemoryStore`, `StoreBase` and `Kind`.

            ```razor
            <FixtureIconButton Icon="x" />
            ```
            """;

        Assert.Equal(
            [
                "FixtureButton: no example with <FixtureButton>",
                "Formatter: not named on any page",
                "Shapes: no example that calls Area",
            ],
            Missing(Page));
        Assert.Empty(Missing(Page, "`Formatter`\n\n```csharp\nvar area = square.Area();\n```\n\n````razor\n<FixtureButton>\n</FixtureButton>\n````"));

        static IReadOnlyList<string> Missing(params string[] pages) =>
            WithFixture((repository, assemblies, _) => ApiCoverage.Missing(repository, assemblies, pages));
    }

    [Fact]
    public void A_record_lists_its_primary_constructor_and_init_properties_with_the_documentation_of_their_parameters()
    {
        var square = Section("Square");

        Assert.Contains("`Fixture` · record · inherits `Shape`\n\nA square.\n", square);
        Assert.Contains("| `Square(double Side, string? Label = null)` | A square. |", square);
        Assert.Contains("| `Label` (init) | `string?` | An optional label. |", square);
        Assert.Contains("| `Side` (init) | `double` | The length of a side, in `cm`. |", square);
        Assert.Contains("| `Describe()` | `string` | Says it is a square. |", square);
        Assert.Contains("`Fixture` · struct\n\nTwo numbers.", Section("Pair"));
    }

    [Fact]
    public void Extension_methods_are_static_methods_and_overloads_keep_their_order_by_parameter_count()
    {
        var shapes = Section("Shapes");

        Assert.Contains("`Fixture` · service", shapes);
        var one = shapes.IndexOf("| `static Area(Shape shape)` | `double` | The area of `shape`. |", StringComparison.Ordinal);
        var two = shapes.IndexOf("| `static Area(Shape shape, Shape other)` | `double` | The area of two shapes. |", StringComparison.Ordinal);
        Assert.True(one >= 0 && two > one, shapes);
        Assert.Contains("| `static Areas<TShape>(IEnumerable<TShape> shapes, Func<TShape, double>? weight = null)` | `IReadOnlyList<double>` | The areas, one per shape. |", shapes);
    }

    [Fact]
    public void Defaults_constants_tuples_and_obsolete_members_are_written_as_csharp()
    {
        var shapes = Section("Shapes");

        Assert.Contains("| `static WaitAsync(TimeSpan delay, CancellationToken cancellationToken = default)` | `Task` | Waits. |", shapes);
        Assert.Contains("| `static Bounds(IReadOnlyList<int> values, Kind kind = Round)` | `(int, int)?` | The bounds of a list. |", shapes);
        Assert.Contains("| `const MaxSide = 1000.5` | `double` | The largest side a square may have. |", shapes);
        Assert.Contains("| `const DefaultLabel = \"a\\|b\"` | `string` | The default label. |", shapes);
        Assert.Contains("| `static Surface(Shape shape)` | `double` | Old. Obsolete: Use Area. |", shapes);
    }

    [Fact]
    public void Generic_classes_show_nullability_properties_events_indexers_and_operators()
    {
        var box = Section("Box<T>");

        Assert.Contains("| `Box<T>(T value)` | Creates a box holding `value`. |", box);
        Assert.Contains("| `ByKey` (init) | `Dictionary<string, List<T>?>` | The values by key. |", box);
        Assert.Contains("| `Key` (required init) | `string` | A key every box needs. |", box);
        Assert.Contains("| `this[int index]` | `T` | One value by index. |", box);
        Assert.Contains("| `Value` (get, set) | `T` | The value, or the default of `T`. |", box);
        Assert.Contains("| `Changed` | `Action?` | Raised when the value changes. |", box);
        Assert.Contains("| `Put(T value)` | `void` | Puts a value in the box. |", box);
        Assert.Contains("| `Put(T first, T second)` | `void` | Puts two values in the box. |", box);
        Assert.Contains("| `implicit operator Box<T>(T value)` | `Box<T>` | Wraps a value. |", box);
        Assert.Contains("| `Dispose()` | `void` | Performs application-defined tasks", box);
        Assert.DoesNotContain("ToString", box);
    }

    [Fact]
    public void Inheritdoc_takes_the_summary_of_the_implemented_member()
    {
        Assert.Contains("| `Get(string key)` | `string?` | Reads a value. |", Section("MemoryStore"));
    }

    [Fact]
    public void References_are_written_by_their_short_name()
    {
        Assert.Contains("A shape. Read it with `Shapes.Area` or `Square.Side`.", Section("Shape"));
    }

    [Fact]
    public void Components_list_their_parameters_apart_and_leave_out_what_implements_the_framework()
    {
        var button = Section("FixtureButton");

        Assert.Contains("`Fixture` · component · inherits `ComponentBase`", button);
        Assert.Contains("| Parameter | Type | Description |\n| :--- | :--- | :--- |\n| `Label` | `string?` | The text of the button. |\n| `OnClick` | `EventCallback<int>` | Raised on a click. |", button);
        Assert.Contains("| `Clicked` | `bool` | Whether it was clicked. |", button);
        Assert.Contains("| `ClickAsync()` | `Task` | Clicks the button. |", button);
        Assert.DoesNotContain("SetParametersAsync", button);
        Assert.DoesNotContain("Dispose", button);
        Assert.DoesNotContain("Also accepts", button);

        var icon = Section("FixtureIconButton");
        Assert.Contains("`Fixture` · component · inherits `FixtureButton`", icon);
        Assert.Contains("Also accepts the parameters of `FixtureButton`.", icon);
    }

    [Fact]
    public void Enums_list_their_values_in_declaration_order_and_delegates_their_signature()
    {
        Assert.Contains("| Value | Description |\n| :--- | :--- |\n| `Square` | Square corners. |\n| `Round` | Round corners. |", Section("Kind"));
        Assert.Contains("`Fixture` · delegate\n\nFormats a value.\n\n```csharp\ndelegate string Formatter<T>(T value);\n```", Section("Formatter<T>"));
    }

    [Fact]
    public void Short_names_of_documentation_ids()
    {
        Assert.Equal("KlySelectItem", DocStore.ShortName("T:Klyroo.UI.KlySelectItem`1"));
        Assert.Equal("KlyDates.Format", DocStore.ShortName("M:Klyroo.UI.KlyDates.Format(System.DateTimeOffset)"));
        Assert.Equal("FormSchema.For", DocStore.ShortName("M:Klyroo.Form.FormSchema.For``1(System.Action)"));
        Assert.Equal("UndoStack.Redo", DocStore.ShortName("M:Klyroo.Agent.UndoStack`1.Redo"));
        Assert.Equal("Changed", DocStore.ShortName("E:Klyroo.Form.FormController`1.Changed"));
        Assert.Equal("AgentQueryRequest", DocStore.ShortName("M:Klyroo.Agent.AgentQueryRequest.#ctor"));
    }
}
