namespace Klyroo.Playground.Shared;

/// <summary>
/// Breaks the long component tags of a Razor sample the way the samples of the docs are written: the attributes of a tag wider than the limit go on
/// continuation lines aligned under its first attribute, packed up to the limit. Only lines that open a tag (<c>&lt;Name attr...</c>) are touched; the
/// text after the end of the opening tag stays on its last line.
/// </summary>
public static class RazorWrap
{
    /// <summary>The widest line kept as is, in characters: a line of a sample stays readable in the code panel at the widths of the playground.</summary>
    public const int Limit = 100;

    /// <summary>The text with each line wider than <paramref name="limit"/> that opens a tag broken between its attributes.</summary>
    public static string Wrap(string text, int limit = Limit)
    {
        if (text.Split('\n').All(l => l.Length <= limit))
        {
            return text;
        }
        var lines = new List<string>();
        var inRawString = false;
        foreach (var line in text.Split('\n'))
        {
            // The text of a raw string (the code a visitor types in the Display playground) is a value, not markup: it is never reflowed.
            lines.AddRange(line.Length > limit && !inRawString ? WrapLine(line, limit) : [line]);
            if ((line.Split("\"\"\"").Length - 1) % 2 == 1)
            {
                inRawString = !inRawString;
            }
        }
        return string.Join('\n', lines);
    }

    private static IEnumerable<string> WrapLine(string line, int limit)
    {
        var indent = line.Length - line.TrimStart(' ').Length;
        var rest = line[indent..];
        var nameEnd = rest.IndexOf(' ');
        // Only a tag name runs from "<" to the first space: "<p>Some prose" is text, not a tag with attributes.
        if (!rest.StartsWith('<') || rest.StartsWith("</") || nameEnd < 2 || rest[..nameEnd].Contains('>'))
        {
            return [line];
        }
        var tokens = Attributes(rest[(nameEnd + 1)..]);
        if (tokens.Count < 2)
        {
            return [line];
        }

        var head = new string(' ', indent) + rest[..nameEnd];
        var align = new string(' ', head.Length + 1);
        var result = new List<string>();
        var current = head + " " + tokens[0];
        foreach (var token in tokens.Skip(1))
        {
            if (current.Length + 1 + token.Length > limit)
            {
                result.Add(current);
                current = align + token;
            }
            else
            {
                current += " " + token;
            }
        }
        result.Add(current);
        return result;
    }

    /// <summary>The attributes of an opening tag, split on the spaces that are outside quotes and <c>@(...)</c>; the closing <c>/&gt;</c> or <c>&gt;...</c> stays with the last one.</summary>
    private static List<string> Attributes(string text)
    {
        var tokens = new List<string>();
        var start = 0;
        var quote = '\0';
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quote != '\0')
            {
                if (c == quote) quote = '\0';
                continue;
            }
            switch (c)
            {
                case '"' or '\'': quote = c; break;
                case '(' or '[' or '{': depth++; break;
                case ')' or ']' or '}': depth--; break;
                case '>' when depth == 0:
                    // End of the opening tag: everything from here belongs to the last attribute.
                    var tail = text[start..].Trim();
                    if (tail.Length > 0) AddTail(tokens, tail);
                    return tokens;
                case ' ' when depth == 0:
                    if (i > start) tokens.Add(text[start..i]);
                    start = i + 1;
                    break;
            }
        }
        if (start < text.Length) AddTail(tokens, text[start..].Trim());
        return tokens;
    }

    private static void AddTail(List<string> tokens, string tail)
    {
        // A lone "/>" or ">..." is glued to the attribute before it, so a tag never ends on a line of its own.
        if ((tail.StartsWith("/>") || tail.StartsWith('>')) && tokens.Count > 0)
        {
            tokens[^1] += (tail.StartsWith("/>") ? " " : "") + tail;
        }
        else
        {
            tokens.Add(tail);
        }
    }
}
