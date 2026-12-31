using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace KlyrooAdminApp.Services;

/// <summary>
/// A stand-in for a language model, so that the assistant works with no key and no request: it recognises a few sentences and calls the tools a model would
/// call. The tools, the bridge and the approval are the real ones. Replace it with the <see cref="IChatClient"/> of your provider.
/// </summary>
public sealed partial class ScriptedModel : IChatClient
{
    private const string Help =
        "I am a script that runs in your browser, not a language model. I know these requests:\n\n" +
        "- **Which customers are at risk?**\n- **Compare the regions**\n- **Add a customer called Blue Fin in APAC**\n- **What do you see on this page?**";

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var history = messages.ToList();
        var (text, call) = history[^1].Role == ChatRole.Tool ? AfterTool(history) : AfterUser(history[^1].Text);

        var id = Guid.NewGuid().ToString("N");
        foreach (var word in Words().Split(text))
        {
            await Task.Delay(18, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, word) { MessageId = id };
        }
        if (call is not null) yield return new ChatResponseUpdate(ChatRole.Assistant, [call]) { MessageId = id };
    }

    public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        GetStreamingResponseAsync(messages, options, cancellationToken).ToChatResponseAsync(cancellationToken);

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType == typeof(ScriptedModel) ? this : null;

    public void Dispose()
    {
    }

    private static (string Text, FunctionCallContent? Call) AfterUser(string text)
    {
        if (NewCustomer().Match(text) is { Success: true } match)
        {
            var name = match.Groups["name"].Value.Trim();
            var region = Choices.Regions.FirstOrDefault(r => text.Contains(r, StringComparison.OrdinalIgnoreCase)) ?? Choices.Regions[0];
            var domain = string.Concat(name.ToLowerInvariant().Where(char.IsAsciiLetterOrDigit));
            return ($"I fill in the form for **{name}**.", Act("act", ("Company", "setValue", name), ("Contact email", "setValue", $"hello@{domain}.example"), ("Region", "setValue", region)));
        }
        if (text.Contains("risk", StringComparison.OrdinalIgnoreCase)) return ("", Call("customers_at_risk", []));
        if (text.Contains("region", StringComparison.OrdinalIgnoreCase)) return ("", Call("revenue_by_region", []));
        if (text.Contains("see", StringComparison.OrdinalIgnoreCase) || text.Contains("page", StringComparison.OrdinalIgnoreCase)) return ("", Call("snapshot", []));
        return (Help, null);
    }

    private static (string Text, FunctionCallContent? Call) AfterTool(List<ChatMessage> history)
    {
        var name = history.SelectMany(m => m.Contents).OfType<FunctionCallContent>().LastOrDefault()?.Name;
        var result = history[^1].Contents.OfType<FunctionResultContent>().LastOrDefault()?.Result?.ToString() ?? "";
        return name switch
        {
            "act" => ("The form is ready, and you can still change it. Creating the customer needs your approval.", Act("act_with_approval", ("New customer", "submit", null))),
            "act_with_approval" => (result.Contains("\"ok\":true", StringComparison.OrdinalIgnoreCase)
                ? "Done. The customer is in the list, and on the dashboard."
                : "Nothing was created. The form keeps its values: change them and ask again, or send it yourself.", null),
            "snapshot" => ("This is what an assistant reads of the page, as text and without a screenshot:\n\n```text\n" + result + "\n```", null),
            _ => (result, null),
        };
    }

    private static FunctionCallContent Act(string tool, params (string Ref, string Action, string? Value)[] steps)
    {
        var list = new JsonArray();
        foreach (var (target, action, value) in steps)
        {
            var step = new JsonObject { ["ref"] = target, ["action"] = action };
            if (value is not null) step["args"] = new JsonArray(JsonValue.Create(value));
            list.Add((JsonNode)step);
        }
        using var json = JsonDocument.Parse(list.ToJsonString());
        return Call(tool, new() { ["steps"] = json.RootElement.Clone() });
    }

    private static FunctionCallContent Call(string name, Dictionary<string, object?> arguments) => new("call-" + Guid.NewGuid().ToString("N")[..8], name, arguments);

    [GeneratedRegex(@"(?<=\s)")]
    private static partial Regex Words();

    [GeneratedRegex(@"\b(?:add|create|new)\b.*?\b(?:called|named)\s+(?<name>.+?)(?:\s+in\s+\w+)?[.!]?$", RegexOptions.IgnoreCase)]
    private static partial Regex NewCustomer();
}
