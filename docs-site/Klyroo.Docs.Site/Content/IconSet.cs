using System.Text.Json;
using System.Text.Json.Serialization;

namespace Klyroo.Docs.Site.Content;

/// <summary>One icon of a set: its name, the markup that goes inside its <c>svg</c> element, other names that reach it, and whether the library embeds it.</summary>
public sealed record IconEntry(
    [property: JsonPropertyName("n")] string Name,
    [property: JsonPropertyName("b")] string Body,
    [property: JsonPropertyName("a")] IReadOnlyList<string>? Aliases = null,
    [property: JsonPropertyName("x")] bool Builtin = false);

/// <summary>
/// An icon set drawn by the gallery of a page (<c>docs/icons/lucide.json</c>, written by the repository that owns the set): the Iconify prefix, the license, the size of the
/// drawing area and the icons.
/// </summary>
public sealed record IconSet(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("prefix")] string Prefix,
    [property: JsonPropertyName("license")] string License,
    [property: JsonPropertyName("licenseUrl")] string LicenseUrl,
    [property: JsonPropertyName("size")] int Size,
    [property: JsonPropertyName("icons")] IReadOnlyList<IconEntry> Icons)
{
    /// <summary>Reads a set from its JSON file; a file that is not one is a <see cref="ContentException"/> that names it.</summary>
    public static IconSet Load(string path, string displayPath)
    {
        try
        {
            var set = JsonSerializer.Deserialize<IconSet>(File.ReadAllText(path));
            if (set is null || set.Icons.Count == 0 || set.Prefix.Length == 0 || set.Size <= 0)
            {
                throw new ContentException($"{displayPath}: an icon set needs a prefix, a size and icons.");
            }
            return set;
        }
        catch (JsonException error)
        {
            throw new ContentException($"{displayPath}: {error.Message}", error);
        }
    }
}
