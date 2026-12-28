using System.ComponentModel;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;
using ChatRole = Microsoft.Extensions.AI.ChatRole;

namespace Klyroo.Stack.Site.Client.Examples;

/// <summary>
/// The model of the KlyAgentChat example: it needs no key and no network. It streams canned Markdown word by word, places an order through a tool that
/// waits for Approve, and fails once on demand, so every state of the chat can be seen (and tested). Each prompt is matched by a word:
/// "long" streams for several seconds, "unsafe" answers with raw HTML and a <c>javascript:</c> link, "fail" fails with a 429 the first time and succeeds on
/// Retry, "order" asks to place an order. Replace it with the <c>IChatClient</c> of your provider.
/// </summary>
public sealed partial class AgentChatDemo : IChatClient
{
    /// <summary>The answer to any other prompt: bold text, inline code and a link.</summary>
    public const string DefaultReply = "Sure. I can **place an order** once you approve it, or show some `code`. The [Markdown guide](https://commonmark.org/help/) opens in a new tab.";

    /// <summary>An answer a prompt injection could write: an image whose error handler runs script and a <c>javascript:</c> link.</summary>
    public const string UnsafeReply = "Look at this <img src=x onerror=\"alert('img')\"> picture and [click me](javascript:alert('link')) now.";

    /// <summary>The answer that streams for several seconds, long enough to stop it.</summary>
    public static readonly string LongReply = string.Join(' ', Enumerable.Range(1, 120).Select(i => $"word{i}")) + ".";

    /// <summary>The answer after a failed request was retried.</summary>
    public const string RecoveredReply = "This time it worked.";

    private readonly HashSet<string> _failed = [];

    /// <summary>Creates the model and its tools.</summary>
    public AgentChatDemo()
    {
        Tools = [new ApprovalRequiredAIFunction(AIFunctionFactory.Create(PlaceOrder, "place_order"))];
    }

    /// <summary>The tools of the model: <c>place_order</c> waits for the approval of the user.</summary>
    public IReadOnlyList<AITool> Tools { get; }

    /// <summary>How many orders the tool placed: it only runs after Approve.</summary>
    public int OrdersPlaced { get; private set; }

    /// <summary>Raised when the tool placed an order.</summary>
    public event Action? OrderPlaced;

    [Description("Places an order. Needs the approval of the user.")]
    private string PlaceOrder([Description("What to order.")] string item, [Description("How many.")] int quantity)
    {
        OrdersPlaced++;
        OrderPlaced?.Invoke();
        return $"Order {2000 + OrdersPlaced} placed: {quantity} × {item}.";
    }

    /// <inheritdoc />
    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var last = messages.Last();

        // After the tool ran, or was refused: say so.
        if (last.Role == ChatRole.Tool && last.Contents.OfType<FunctionResultContent>().LastOrDefault() is { } result)
        {
            var text = result.Result?.ToString() ?? "";
            await foreach (var update in Words(text.StartsWith("Order ", StringComparison.Ordinal) ? $"Done: **{text}**" : "All right, I did not place the order.", 25, cancellationToken))
            {
                yield return update;
            }
            yield break;
        }

        var prompt = last.Text;
        if (prompt.Contains("order", StringComparison.OrdinalIgnoreCase))
        {
            await foreach (var update in Words("I can place it once you approve.", 25, cancellationToken))
            {
                yield return update;
            }
            var quantity = Number().Match(prompt) is { Success: true } number ? int.Parse(number.Value, System.Globalization.CultureInfo.InvariantCulture) : 1;
            yield return new ChatResponseUpdate(ChatRole.Assistant,
                [new FunctionCallContent("call-" + Guid.NewGuid().ToString("N")[..8], "place_order", new Dictionary<string, object?> { ["item"] = "mug", ["quantity"] = quantity })]);
            yield break;
        }
        if (prompt.Contains("fail", StringComparison.OrdinalIgnoreCase) && _failed.Add(prompt))
        {
            await foreach (var update in Words("Let me think about", 25, cancellationToken))
            {
                yield return update;
            }
            throw new HttpRequestException("Rate limit reached (simulated).", null, HttpStatusCode.TooManyRequests);
        }
        var answer = prompt.Contains("fail", StringComparison.OrdinalIgnoreCase) ? RecoveredReply
            : prompt.Contains("unsafe", StringComparison.OrdinalIgnoreCase) ? UnsafeReply
            : prompt.Contains("long", StringComparison.OrdinalIgnoreCase) ? LongReply
            : DefaultReply;
        await foreach (var update in Words(answer, answer == LongReply ? 60 : 25, cancellationToken))
        {
            yield return update;
        }
    }

    // Word by word, like a model streams tokens.
    private static async IAsyncEnumerable<ChatResponseUpdate> Words(string text, int delay, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString("N");
        foreach (var word in Regex.Split(text, @"(?<=\s)"))
        {
            await Task.Delay(delay, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, word) { MessageId = id };
        }
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType == typeof(AgentChatDemo) ? this : null;

    /// <inheritdoc />
    public void Dispose()
    {
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();
}
