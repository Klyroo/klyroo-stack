using System.Diagnostics;
using ModelContextProtocol;

namespace Klyroo.Stack.Mcp.Tests;

/// <summary>Runs the classes that measure time alone, after the parallel tests, so other tests do not take their CPU.</summary>
[CollectionDefinition(nameof(TimingCollection), DisableParallelization = true)]
public sealed class TimingCollection;

[Collection(nameof(TimingCollection))]
public class InputLimitTests
{
    // A long query must cost about the same as a short one: the work is bounded, not proportional to the input.
    private static string Long(int words) => "modal " + string.Join(' ', Enumerable.Range(0, words).Select(i => "word" + i));

    // The fastest of a few runs: a run that the machine paused (another process, a GC) does not count, as it would with one run.
    private static long FastestMs(Action action, int runs = 5)
    {
        action();
        var fastest = long.MaxValue;
        for (var i = 0; i < runs; i++)
        {
            var watch = Stopwatch.StartNew();
            action();
            fastest = Math.Min(fastest, watch.ElapsedMilliseconds);
        }
        return fastest;
    }

    // The long input may cost a few times the short one (it fills the clipped length), never in proportion to its size. The bound is
    // relative, so a loaded machine slows both sides, with a floor that a run on any machine passes.
    private static void AssertBounded(Action shortInput, Action longInput)
    {
        var shortMs = FastestMs(shortInput);
        var longMs = FastestMs(longInput);
        Assert.True(longMs <= Math.Max(500, 10 * shortMs), $"long input {longMs} ms, short input {shortMs} ms");
    }

    [Fact]
    public void A_400_word_query_is_answered_fast_and_still_finds_the_component()
    {
        var query = Long(400);
        Assert.True(query.Length > 2000);

        AssertBounded(() => TestSupport.Service.SearchComponents("modal", null, 5), () => TestSupport.Service.SearchComponents(query, null, 5));
        Assert.Contains(TestSupport.Service.SearchComponents(query, null, 5), h => h.Item.Slug == "modal");
    }

    [Fact]
    public void An_unknown_name_that_is_very_long_resolves_fast_through_the_tools()
    {
        var name = string.Join(' ', Enumerable.Range(0, 400).Select(i => "button" + i));

        AssertBounded(
            () => Assert.Throws<McpException>(() => TestSupport.Tools.GetComponent("buton0")),
            () => Assert.Throws<McpException>(() => TestSupport.Tools.GetComponent(name)));
        Assert.Contains("No component named", Assert.Throws<McpException>(() => TestSupport.Tools.GetComponent(name)).Message);
    }

    [Fact]
    public void Close_components_of_a_huge_name_is_bounded()
    {
        var huge = new string((char)120, 3000) + " " + Long(300);

        AssertBounded(() => TestSupport.Service.CloseComponents("buton"), () => TestSupport.Service.CloseComponents(huge));
    }

    // The HTTP endpoint is public: a request of a few megabytes must not be split and lowercased whole, nor come back whole.
    // No time bound here: on a loaded machine it measures the machine, and the size of the answers is what the fix guarantees.
    private static readonly string Huge = "theming " + string.Join(' ', Enumerable.Range(0, 200_000).Select(i => "w" + i));

    [Fact]
    public void Every_search_tool_clips_a_huge_query_and_does_not_echo_it_whole()
    {
        string[] answers =
        [
            TestSupport.Tools.SearchDocumentation(Huge),
            TestSupport.Tools.SearchIcons(Huge),
            TestSupport.Tools.ListExamples(query: Huge),
            TestSupport.Tools.SearchComponents(Huge),
        ];

        Assert.All(answers, answer => Assert.True(answer.Length < 20_000, $"answered {answer.Length} characters"));
        // The words that fit in the clipped query still count.
        Assert.Contains("theming", answers[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void An_error_about_a_huge_name_quotes_only_its_start()
    {
        McpException[] errors =
        [
            Assert.Throws<McpException>(() => TestSupport.Tools.GetComponent(Huge)),
            Assert.Throws<McpException>(() => TestSupport.Tools.GetExample(Huge)),
            Assert.Throws<McpException>(() => TestSupport.Tools.GetDocumentationPage(Huge)),
            Assert.Throws<McpException>(() => TestSupport.Tools.GetDocumentationPage("/docs/theming", Huge)),
            Assert.Throws<McpException>(() => TestSupport.Tools.ResolveModule(Huge)),
            Assert.Throws<McpException>(() => TestSupport.Tools.SearchComponents("button", Huge)),
        ];

        Assert.All(errors, error => Assert.True(error.Message.Length < 20_000, $"{error.Message.Length} characters"));
    }

    [Fact]
    public void The_implement_prompt_quotes_only_the_start_of_a_huge_component_name()
    {
        var prompts = new DocsPrompts(TestSupport.Service);

        var error = Assert.Throws<McpException>(() => prompts.ImplementComponentWithProps(Huge, "a primary button"));

        Assert.True(error.Message.Length < 20_000, $"{error.Message.Length} characters");
        Assert.StartsWith("No component named 'theming w0 w1", error.Message);
    }
}
