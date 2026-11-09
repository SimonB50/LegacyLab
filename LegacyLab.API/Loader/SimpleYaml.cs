using System;
using System.Collections.Generic;

namespace LegacyLab.API.Loader;

/// <summary>
/// A minimal YAML reader for LegacyLab's own files. YamlDotNet cannot be used on every game version (it fails on
/// 5.1.1), so files the API itself must read everywhere use this subset instead.
/// </summary>
/// <remarks>
/// Supported: nested maps (<c>key: value</c>, <c>key:</c> followed by an indented block), block lists
/// (<c>- item</c>), inline lists (<c>[a, b]</c>), single/double quoted scalars and <c>#</c> comments.
/// Maps become <see cref="Dictionary{TKey,TValue}"/> of <see cref="string"/> to <see cref="object"/> (keys are
/// case-insensitive), lists become <see cref="List{T}"/> of <see cref="object"/>, scalars become
/// <see cref="string"/>; an empty value is <see langword="null"/>.
/// </remarks>
internal static class SimpleYaml
{
    /// <summary>
    /// Parses a document whose root is a map.
    /// </summary>
    /// <param name="text">The YAML text.</param>
    /// <returns>The root map.</returns>
    /// <exception cref="FormatException">The text uses unsupported or invalid syntax.</exception>
    public static Dictionary<string, object> Parse(string text)
    {
        List<Line> lines = Tokenize(text);
        if (lines.Count == 0)
            return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        int index = 0;
        Dictionary<string, object> root = ParseMap(lines, ref index, lines[0].Indent);

        if (index < lines.Count)
            throw Error(lines[index], "unexpected indentation");

        return root;
    }

    private static object ParseBlock(List<Line> lines, ref int index, int parentIndent)
    {
        if (index >= lines.Count || lines[index].Indent <= parentIndent)
            return null;

        int indent = lines[index].Indent;
        return IsListItem(lines[index].Text) ? ParseList(lines, ref index, indent) : ParseMap(lines, ref index, indent);
    }

    private static Dictionary<string, object> ParseMap(List<Line> lines, ref int index, int indent)
    {
        Dictionary<string, object> map = new(StringComparer.OrdinalIgnoreCase);

        while (index < lines.Count && lines[index].Indent == indent)
        {
            Line line = lines[index];
            int colon = FindUnquoted(line.Text, ':', requireSpaceAfter: true);
            if (colon < 0)
                throw Error(line, "expected 'key: value'");

            string key = Unquote(line.Text.Substring(0, colon).Trim()) ?? string.Empty;
            string rest = line.Text.Substring(colon + 1).Trim();
            index++;

            map[key] = rest.Length > 0 ? ParseValue(rest, line) : ParseBlock(lines, ref index, indent);
        }

        return map;
    }

    private static List<object> ParseList(List<Line> lines, ref int index, int indent)
    {
        List<object> list = new();

        while (index < lines.Count && lines[index].Indent == indent && IsListItem(lines[index].Text))
        {
            Line line = lines[index];
            string rest = line.Text.Substring(1).Trim();
            index++;

            list.Add(rest.Length > 0 ? ParseValue(rest, line) : ParseBlock(lines, ref index, indent));
        }

        return list;
    }

    private static object ParseValue(string value, Line line)
    {
        if (!value.StartsWith("[", StringComparison.Ordinal))
            return Unquote(value);

        if (!value.EndsWith("]", StringComparison.Ordinal))
            throw Error(line, "unterminated inline list");

        List<object> list = new();
        string inner = value.Substring(1, value.Length - 2);
        if (inner.Trim().Length == 0)
            return list;

        int start = 0;
        int comma;
        while ((comma = FindUnquoted(inner.Substring(start), ',', requireSpaceAfter: false)) >= 0)
        {
            list.Add(Unquote(inner.Substring(start, comma).Trim()));
            start += comma + 1;
        }

        list.Add(Unquote(inner.Substring(start).Trim()));
        return list;
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2)
        {
            if (value[0] == '\'' && value[value.Length - 1] == '\'')
                return value.Substring(1, value.Length - 2).Replace("''", "'");

            if (value[0] == '"' && value[value.Length - 1] == '"')
                return value.Substring(1, value.Length - 2).Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        return value.Length == 0 || value == "~" || value == "null" ? null : value;
    }

    /// <summary>
    /// A list item is "-" alone or "- value"; "-value" (e.g. a denied permission in a map value) is a scalar.
    /// </summary>
    private static bool IsListItem(string text) => text == "-" || text.StartsWith("- ", StringComparison.Ordinal);

    /// <summary>
    /// Finds <paramref name="target"/> outside quoted sections. Quotes only open at the start of a token, so
    /// apostrophes inside words are plain text.
    /// </summary>
    private static int FindUnquoted(string text, char target, bool requireSpaceAfter)
    {
        char quote = '\0';
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quote != '\0')
            {
                if (c == quote)
                    quote = '\0';
            }
            else if ((c == '\'' || c == '"') && IsTokenStart(text, i))
            {
                quote = c;
            }
            else if (c == target && (!requireSpaceAfter || i + 1 == text.Length || text[i + 1] == ' '))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsTokenStart(string text, int index) => index == 0 || " \t:[,-".IndexOf(text[index - 1]) >= 0;

    private static List<Line> Tokenize(string text)
    {
        List<Line> lines = new();
        string[] raw = text.Replace("\r\n", "\n").Split('\n');

        for (int i = 0; i < raw.Length; i++)
        {
            string content = StripComment(raw[i]).TrimEnd();
            if (content.Trim().Length == 0)
                continue;

            int indent = content.Length - content.TrimStart().Length;
            if (content.Substring(0, indent).IndexOf('\t') >= 0)
                throw new FormatException($"Line {i + 1}: tabs are not allowed for indentation.");

            lines.Add(new Line(i + 1, indent, content.Trim()));
        }

        return lines;
    }

    private static string StripComment(string text)
    {
        char quote = '\0';
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quote != '\0')
            {
                if (c == quote)
                    quote = '\0';
            }
            else if ((c == '\'' || c == '"') && IsTokenStart(text, i))
            {
                quote = c;
            }
            else if (c == '#' && (i == 0 || text[i - 1] == ' ' || text[i - 1] == '\t'))
            {
                // '#' inside a word (e.g. a hex color) is not a comment.
                return text.Substring(0, i);
            }
        }

        return text;
    }

    private static FormatException Error(Line line, string message) => new($"Line {line.Number}: {message}.");

    private readonly struct Line
    {
        public Line(int number, int indent, string text)
        {
            Number = number;
            Indent = indent;
            Text = text;
        }

        public int Number { get; }

        public int Indent { get; }

        public string Text { get; }
    }
}
