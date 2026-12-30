namespace Klyroo.Playground.Shared;

/// <summary>One choice of a select knob: the value, its label, the text it has in the address and what it does, shown under the knob while it is chosen.</summary>
public sealed record PgOption<T>(T Value, string Label, string Token, string? Hint = null);

public static class PgOptions
{
    /// <summary>Every value of an enum, each with what it does when <paramref name="hint"/> says it.</summary>
    public static IReadOnlyList<PgOption<TEnum>> Of<TEnum>(Func<TEnum, string?>? hint = null) where TEnum : struct, Enum =>
        [.. Enum.GetValues<TEnum>().Select(v => new PgOption<TEnum>(v, v.ToString(), v.ToString(), hint?.Invoke(v)))];

    public static IReadOnlyList<PgOption<string>> Of(params string[] values) =>
        [.. values.Select(v => new PgOption<string>(v, v, v))];

    public static IReadOnlyList<PgOption<string>> Of(params (string Value, string Label)[] values) =>
        [.. values.Select(v => new PgOption<string>(v.Value, v.Label, v.Value))];

    public static IReadOnlyList<PgOption<string>> Of(params (string Value, string Label, string Hint)[] values) =>
        [.. values.Select(v => new PgOption<string>(v.Value, v.Label, v.Value, v.Hint))];
}
