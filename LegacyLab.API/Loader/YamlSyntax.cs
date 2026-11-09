using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LegacyLab.API.Loader;

/// <summary>
/// An ordered YAML mapping. Keys are case-insensitive; entries may carry a comment written above them.
/// </summary>
internal sealed class YamlMap : IEnumerable<KeyValuePair<string, object>>
{
    private readonly List<string> _keys = new();
    private readonly Dictionary<string, object> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _comments = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _keys.Count;

    public bool TryGetValue(string key, out object value) => _values.TryGetValue(key, out value);

    /// <summary>
    /// Adds or replaces an entry. A replaced entry keeps its position.
    /// </summary>
    public void Set(string key, object value, string comment = null)
    {
        if (!_values.ContainsKey(key))
            _keys.Add(key);

        _values[key] = value;
        if (comment != null)
            _comments[key] = comment;
    }

    public string GetComment(string key) => _comments.TryGetValue(key, out string comment) ? comment : null;

    public IEnumerator<KeyValuePair<string, object>> GetEnumerator()
    {
        foreach (string key in _keys)
            yield return new KeyValuePair<string, object>(key, _values[key]);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// A scalar written verbatim (numbers, booleans, enum names), as opposed to strings, which are quoted when needed.
/// </summary>
internal sealed class YamlPlain
{
    public YamlPlain(string text)
    {
        Text = text;
    }

    public string Text { get; }
}

/// <summary>
/// Reads and writes the YAML subset used by LegacyLab: block mappings and sequences (including YamlDotNet's
/// indentless sequences and "- key: value" items), flow collections, plain/quoted/multi-line scalars and literal or
/// folded block scalars (<c>|</c>, <c>&gt;</c> with <c>-</c>/<c>+</c> chomping). Anchors, tags and multiple
/// documents are not supported.
/// </summary>
/// <remarks>
/// The tree consists of <see cref="YamlMap"/>, <see cref="List{T}"/> of <see cref="object"/>, <see cref="string"/>
/// scalars and <see langword="null"/>. Written trees may also contain <see cref="YamlPlain"/>.
/// </remarks>
internal static class YamlSyntax
{
    private const int MaxDepth = 64;

    /// <summary>
    /// Parses a document whose root is a mapping.
    /// </summary>
    /// <exception cref="FormatException">The text is invalid or uses unsupported syntax.</exception>
    public static YamlMap Parse(string text) => new Reader(text ?? string.Empty).ParseDocument();

    /// <summary>
    /// Writes a mapping as a YAML document.
    /// </summary>
    public static string Write(YamlMap root)
    {
        StringBuilder builder = new();
        WriteMap(builder, root, 0, writeComments: true, topLevel: true);
        return builder.ToString();
    }

    #region Writing

    private static void WriteMap(StringBuilder builder, YamlMap map, int indent, bool writeComments, bool topLevel)
    {
        bool first = true;
        foreach (KeyValuePair<string, object> entry in map)
        {
            string comment = writeComments ? map.GetComment(entry.Key) : null;
            if (comment != null)
            {
                if (!first && topLevel)
                    builder.Append('\n');

                foreach (string line in comment.Replace("\r\n", "\n").Split('\n'))
                    builder.Append(' ', indent).Append("# ").Append(line).Append('\n');
            }

            builder.Append(' ', indent).Append(FormatKey(entry.Key)).Append(':');
            WriteValue(builder, entry.Value, indent, writeComments);
            first = false;
        }
    }

    /// <summary>
    /// Writes the value part after "key:" or "-" (the caller has written the indicator).
    /// </summary>
    private static void WriteValue(StringBuilder builder, object value, int indent, bool writeComments)
    {
        switch (value)
        {
            case YamlMap map when map.Count == 0:
                builder.Append(" {}\n");
                break;

            case YamlMap map:
                builder.Append('\n');
                WriteMap(builder, map, indent + 2, writeComments, topLevel: false);
                break;

            case IList list when list.Count == 0:
                builder.Append(" []\n");
                break;

            case IList list:
                builder.Append('\n');
                WriteList(builder, list, indent + 2);
                break;

            case string text when text.IndexOf('\n') >= 0 && CanWriteLiteral(text):
                WriteLiteral(builder, text, indent + 2);
                break;

            default:
                builder.Append(' ').Append(FormatScalar(value)).Append('\n');
                break;
        }
    }

    private static void WriteList(StringBuilder builder, IList list, int indent)
    {
        foreach (object item in list)
        {
            if (item is YamlMap map && map.Count > 0)
            {
                // "- " takes the place of the first key's indentation.
                StringBuilder nested = new();
                WriteMap(nested, map, indent + 2, writeComments: false, topLevel: false);
                builder.Append(' ', indent).Append("- ").Append(nested.ToString(indent + 2, nested.Length - indent - 2));
                continue;
            }

            builder.Append(' ', indent).Append('-');
            WriteValue(builder, item, indent, writeComments: false);
        }
    }

    private static bool CanWriteLiteral(string text)
    {
        // Leading spaces on the first line would need an indentation indicator; control characters need escapes.
        if (text.Length == 0 || text[0] == ' ')
            return false;

        foreach (char c in text)
        {
            if (c < ' ' && c != '\n')
                return false;
        }

        return true;
    }

    private static void WriteLiteral(StringBuilder builder, string text, int indent)
    {
        int trailing = 0;
        while (trailing < text.Length && text[text.Length - 1 - trailing] == '\n')
            trailing++;

        builder.Append(trailing == 0 ? " |-\n" : trailing == 1 ? " |\n" : " |+\n");

        string body = text.Substring(0, text.Length - trailing);
        foreach (string line in body.Split('\n'))
        {
            if (line.Length > 0)
                builder.Append(' ', indent).Append(line);

            builder.Append('\n');
        }

        for (int i = 1; i < trailing; i++)
            builder.Append('\n');
    }

    private static string FormatKey(string key) => NeedsQuotes(key) || key.IndexOf(':') >= 0 ? Quote(key) : key;

    private static string FormatScalar(object value) => value switch
    {
        null => "~",
        YamlPlain plain => plain.Text,
        string text => NeedsQuotes(text) ? Quote(text) : text,
        _ => Quote(Convert.ToString(value, CultureInfo.InvariantCulture)),
    };

    private static bool NeedsQuotes(string text)
    {
        if (text.Length == 0)
            return true;

        if ("-?:,[]{}#&*!|>'\"%@`".IndexOf(text[0]) >= 0 || char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[text.Length - 1]))
            return true;

        if (text.IndexOf(": ", StringComparison.Ordinal) >= 0 || text.IndexOf(" #", StringComparison.Ordinal) >= 0 || text.EndsWith(":", StringComparison.Ordinal))
            return true;

        foreach (char c in text)
        {
            if (c < ' ')
                return true;
        }

        switch (text.ToLowerInvariant())
        {
            case "~":
            case "null":
            case "true":
            case "false":
            case "yes":
            case "no":
            case "on":
            case "off":
                return true;
        }

        // Keep strings that look like numbers strings for other YAML tools.
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    private static string Quote(string text)
    {
        bool hasControl = false;
        foreach (char c in text)
        {
            if (c < ' ')
            {
                hasControl = true;
                break;
            }
        }

        if (!hasControl)
            return "'" + text.Replace("'", "''") + "'";

        StringBuilder builder = new("\"");
        foreach (char c in text)
        {
            switch (c)
            {
                case '\\': builder.Append("\\\\"); break;
                case '"': builder.Append("\\\""); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                default:
                    if (c < ' ')
                        builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else
                        builder.Append(c);

                    break;
            }
        }

        return builder.Append('"').ToString();
    }

    #endregion

    /// <summary>
    /// A recursive-descent reader over indentation-structured lines.
    /// </summary>
    private sealed class Reader
    {
        private readonly string[] _raw;
        private readonly List<Line> _lines = new();
        private int _index;
        private int _depth;

        public Reader(string text)
        {
            _raw = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            Tokenize();
        }

        public YamlMap ParseDocument()
        {
            if (_lines.Count == 0)
                return new YamlMap();

            if (IsListItem(_lines[0].Text))
                throw Error(_lines[0], "the document root must be a mapping");

            YamlMap root = ParseMap(_lines[0].Indent);
            if (_index < _lines.Count)
                throw Error(_lines[_index], "unexpected indentation");

            return root;
        }

        private static bool IsListItem(string text) => text == "-" || text.StartsWith("- ", StringComparison.Ordinal);

        private static bool IsBlockScalarHeader(string text)
        {
            if (text.Length == 0 || (text[0] != '|' && text[0] != '>') || text.Length > 3)
                return false;

            for (int i = 1; i < text.Length; i++)
            {
                if (text[i] != '-' && text[i] != '+' && (text[i] < '1' || text[i] > '9'))
                    return false;
            }

            return true;
        }

        private static bool IsTokenStart(string text, int index) => index == 0 || " \t:[,{-".IndexOf(text[index - 1]) >= 0;

        /// <summary>
        /// Gets a value indicating whether the character at <paramref name="index"/> starts an escape inside a quoted
        /// scalar: <c>''</c> in single quotes or a backslash in double quotes.
        /// </summary>
        private static bool IsEscapeInQuote(string text, int index, char quote) =>
            index + 1 < text.Length && (quote == '\'' ? text[index] == '\'' && text[index + 1] == '\'' : text[index] == '\\');

        /// <summary>
        /// Finds a mapping ':' (followed by a space or the end of the text) outside quotes and flow collections.
        /// </summary>
        private static int FindKeySeparator(string text)
        {
            char quote = '\0';
            int flow = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quote != '\0')
                {
                    if (IsEscapeInQuote(text, i, quote))
                        i++;
                    else if (c == quote)
                        quote = '\0';
                }
                else if ((c == '\'' || c == '"') && IsTokenStart(text, i))
                {
                    quote = c;
                }
                else if (c == '[' || c == '{')
                {
                    flow++;
                }
                else if (c == ']' || c == '}')
                {
                    flow--;
                }
                else if (c == ':' && flow == 0 && (i + 1 == text.Length || text[i + 1] == ' '))
                {
                    return i;
                }
            }

            return -1;
        }

        private static string StripComment(string text)
        {
            char quote = '\0';
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quote != '\0')
                {
                    if (IsEscapeInQuote(text, i, quote))
                        i++;
                    else if (c == quote)
                        quote = '\0';
                }
                else if ((c == '\'' || c == '"') && IsTokenStart(text, i))
                {
                    quote = c;
                }
                else if (c == '#' && (i == 0 || text[i - 1] == ' ' || text[i - 1] == '\t'))
                {
                    return text.Substring(0, i);
                }
            }

            return text;
        }

        private static int LeadingSpaces(string text)
        {
            int count = 0;
            while (count < text.Length && text[count] == ' ')
                count++;

            return count;
        }

        private void Tokenize()
        {
            for (int i = 0; i < _raw.Length; i++)
            {
                string trimmed = _raw[i].Trim();
                if (trimmed == "---" || trimmed == "..." || trimmed.StartsWith("%", StringComparison.Ordinal))
                    continue;

                string content = StripComment(_raw[i]).TrimEnd();
                if (content.Trim().Length == 0)
                    continue;

                int indent = content.Length - content.TrimStart().Length;
                bool tabs = content.Substring(0, indent).IndexOf('\t') >= 0;
                _lines.Add(new Line(i, indent, content.Trim(), tabs));
            }
        }

        private void Enter(Line line)
        {
            if (++_depth > MaxDepth)
                throw Error(line, "nesting is too deep");

            if (line.HasTabIndent)
                throw Error(line, "tabs are not allowed for indentation");
        }

        private YamlMap ParseMap(int indent)
        {
            YamlMap map = new();

            while (_index < _lines.Count && _lines[_index].Indent == indent)
            {
                Line line = _lines[_index];
                Enter(line);

                if (IsListItem(line.Text))
                    throw Error(line, "unexpected list item");

                int colon = FindKeySeparator(line.Text);
                if (colon < 0)
                    throw Error(line, "expected 'key: value'");

                string key = ParseScalar(line.Text.Substring(0, colon).Trim(), line) ?? string.Empty;
                string rest = line.Text.Substring(colon + 1).Trim();
                _index++;

                map.Set(key, ParseValue(rest, line, indent, indentlessListAllowed: true));
                _depth--;
            }

            return map;
        }

        private List<object> ParseList(int indent)
        {
            List<object> list = new();

            while (_index < _lines.Count && _lines[_index].Indent == indent && IsListItem(_lines[_index].Text))
            {
                Line line = _lines[_index];
                Enter(line);

                string rest = line.Text.Substring(1).TrimStart();
                int contentIndent = indent + (line.Text.Length - rest.Length);

                if (rest.Length == 0)
                {
                    _index++;
                    list.Add(ParseNode(indent, indentlessListAllowed: false));
                }
                else if (IsListItem(rest) || (FindKeySeparator(rest) >= 0 && rest[0] != '[' && rest[0] != '{'))
                {
                    // "- key: value" starts a mapping (and "- - x" a nested list) aligned with the item's content.
                    _lines[_index] = new Line(line.Number, contentIndent, rest, false);
                    list.Add(IsListItem(rest) ? ParseList(contentIndent) : ParseMap(contentIndent));
                }
                else
                {
                    _index++;
                    list.Add(ParseValue(rest, line, indent, indentlessListAllowed: false));
                }

                _depth--;
            }

            return list;
        }

        /// <summary>
        /// Parses the block node following "key:" or "-" with nothing after it.
        /// </summary>
        private object ParseNode(int parentIndent, bool indentlessListAllowed)
        {
            if (_index >= _lines.Count)
                return null;

            Line next = _lines[_index];

            // YamlDotNet writes sequences at the same indentation as their key.
            if (next.Indent == parentIndent && indentlessListAllowed && IsListItem(next.Text))
                return ParseList(parentIndent);

            if (next.Indent <= parentIndent)
                return null;

            return IsListItem(next.Text) ? ParseList(next.Indent) : ParseMap(next.Indent);
        }

        private object ParseValue(string rest, Line line, int indent, bool indentlessListAllowed)
        {
            if (rest.Length == 0)
                return ParseNode(indent, indentlessListAllowed);

            if (IsBlockScalarHeader(rest))
                return ParseBlockScalar(rest, line, indent);

            if (rest[0] == '[' || rest[0] == '{')
            {
                string flow = rest;
                while (!IsBalanced(flow) && _index < _lines.Count && _lines[_index].Indent > indent)
                    flow += " " + _lines[_index++].Text;

                int position = 0;
                object value = ParseFlow(flow, ref position, line);
                if (flow.Substring(position).Trim().Length > 0)
                    throw Error(line, "unexpected text after a flow collection");

                return value;
            }

            if ((rest[0] == '"' || rest[0] == '\'') && FindClosingQuote(rest, 0) < 0)
                return ParseScalar(ReadMultilineQuoted(rest, line), line);

            // A plain scalar may continue on more indented lines; they are folded with spaces.
            StringBuilder plain = null;
            while (_index < _lines.Count && _lines[_index].Indent > indent && rest[0] != '"' && rest[0] != '\'')
            {
                Line continuation = _lines[_index];
                if (IsListItem(continuation.Text) || FindKeySeparator(continuation.Text) >= 0)
                    throw Error(continuation, "unexpected nested value (is the indentation correct?)");

                (plain ??= new StringBuilder(rest)).Append(' ').Append(continuation.Text);
                _index++;
            }

            return ParseScalar(plain?.ToString() ?? rest, line);
        }

        private string ParseBlockScalar(string header, Line line, int parentIndent)
        {
            bool literal = header[0] == '|';
            char chomping = header.IndexOf('-') >= 0 ? '-' : header.IndexOf('+') >= 0 ? '+' : ' ';
            int explicitIndent = 0;
            foreach (char c in header)
            {
                if (c >= '1' && c <= '9')
                    explicitIndent = c - '0';
            }

            int start = line.Number + 1;
            int contentIndent = -1;
            if (explicitIndent > 0)
            {
                contentIndent = parentIndent + explicitIndent;
            }
            else
            {
                for (int i = start; i < _raw.Length; i++)
                {
                    if (_raw[i].Trim().Length > 0)
                    {
                        contentIndent = LeadingSpaces(_raw[i]);
                        break;
                    }
                }
            }

            List<string> lines = new();
            int end = start;
            if (contentIndent > parentIndent)
            {
                for (; end < _raw.Length; end++)
                {
                    string raw = _raw[end];
                    if (raw.Trim().Length == 0)
                    {
                        lines.Add(string.Empty);
                        continue;
                    }

                    if (LeadingSpaces(raw) < contentIndent)
                        break;

                    lines.Add(raw.Substring(contentIndent));
                }
            }

            // Skip the structural lines that belonged to the block.
            while (_index < _lines.Count && _lines[_index].Number < end)
                _index++;

            int trailingBlank = 0;
            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
                trailingBlank++;
            }

            string content = literal ? string.Join("\n", lines.ToArray()) : Fold(lines);
            if (content.Length == 0)
                return string.Empty;

            return chomping switch
            {
                '-' => content,
                '+' => content + new string('\n', trailingBlank + 1),
                _ => content + "\n",
            };
        }

        private static string Fold(List<string> lines)
        {
            StringBuilder builder = new();
            bool previousMoreIndented = false;
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                bool moreIndented = line.Length > 0 && (line[0] == ' ' || line[0] == '\t');

                // Folding: a single line break becomes a space, an empty line a newline; more-indented lines keep
                // their line breaks.
                if (i > 0)
                {
                    if (line.Length == 0)
                        builder.Append('\n');
                    else if (lines[i - 1].Length > 0)
                        builder.Append(moreIndented || previousMoreIndented ? '\n' : ' ');
                }

                builder.Append(line);
                previousMoreIndented = moreIndented;
            }

            return builder.ToString();
        }

        private string ReadMultilineQuoted(string first, Line line)
        {
            StringBuilder builder = new(first);
            int i = line.Number + 1;
            bool previousBlank = false;

            for (; i < _raw.Length; i++)
            {
                string part = _raw[i].Trim();
                if (part.Length == 0)
                {
                    builder.Append('\n');
                    previousBlank = true;
                    continue;
                }

                if (!previousBlank)
                    builder.Append(' ');

                builder.Append(part);
                previousBlank = false;

                if (FindClosingQuote(builder.ToString(), 0) >= 0)
                {
                    i++;
                    break;
                }
            }

            string text = builder.ToString();
            int closing = FindClosingQuote(text, 0);
            if (closing < 0)
                throw Error(line, "unterminated quoted string");

            if (StripComment(text.Substring(closing + 1)).Trim().Length > 0)
                throw Error(line, "unexpected text after a quoted string");

            while (_index < _lines.Count && _lines[_index].Number < i)
                _index++;

            return text.Substring(0, closing + 1);
        }

        private static int FindClosingQuote(string text, int start)
        {
            char quote = text[start];
            for (int i = start + 1; i < text.Length; i++)
            {
                if (quote == '"' && text[i] == '\\')
                {
                    i++;
                    continue;
                }

                if (text[i] != quote)
                    continue;

                if (quote == '\'' && i + 1 < text.Length && text[i + 1] == '\'')
                {
                    i++;
                    continue;
                }

                return i;
            }

            return -1;
        }

        private static bool IsBalanced(string flow)
        {
            int depth = 0;
            char quote = '\0';
            for (int i = 0; i < flow.Length; i++)
            {
                char c = flow[i];
                if (quote != '\0')
                {
                    if (IsEscapeInQuote(flow, i, quote))
                        i++;
                    else if (c == quote)
                        quote = '\0';
                }
                else if (c == '\'' || c == '"')
                {
                    quote = c;
                }
                else if (c == '[' || c == '{')
                {
                    depth++;
                }
                else if (c == ']' || c == '}')
                {
                    depth--;
                }
            }

            return depth <= 0 && quote == '\0';
        }

        private object ParseFlow(string text, ref int position, Line line)
        {
            SkipSpaces(text, ref position);
            if (position >= text.Length)
                throw Error(line, "unexpected end of a flow collection");

            char c = text[position];
            if (c == '[')
            {
                position++;
                List<object> list = new();
                while (true)
                {
                    SkipSpaces(text, ref position);
                    if (position < text.Length && text[position] == ']')
                    {
                        position++;
                        return list;
                    }

                    list.Add(ParseFlow(text, ref position, line));
                    if (!ExpectSeparator(text, ref position, ']', line))
                        return list;
                }
            }

            if (c == '{')
            {
                position++;
                YamlMap map = new();
                while (true)
                {
                    SkipSpaces(text, ref position);
                    if (position < text.Length && text[position] == '}')
                    {
                        position++;
                        return map;
                    }

                    string key = ReadFlowScalar(text, ref position, isKey: true, line) ?? string.Empty;
                    SkipSpaces(text, ref position);
                    object value = null;
                    if (position < text.Length && text[position] == ':')
                    {
                        position++;
                        value = ParseFlow(text, ref position, line);
                    }

                    map.Set(key, value);
                    if (!ExpectSeparator(text, ref position, '}', line))
                        return map;
                }
            }

            return ReadFlowScalar(text, ref position, isKey: false, line);
        }

        /// <summary>
        /// Consumes ',' (returns <see langword="true"/>) or the closing bracket (returns <see langword="false"/>).
        /// </summary>
        private static bool ExpectSeparator(string text, ref int position, char closing, Line line)
        {
            SkipSpaces(text, ref position);
            if (position < text.Length && text[position] == ',')
            {
                position++;
                return true;
            }

            if (position < text.Length && text[position] == closing)
            {
                position++;
                return false;
            }

            throw Error(line, $"expected ',' or '{closing}' in a flow collection");
        }

        private static string ReadFlowScalar(string text, ref int position, bool isKey, Line line)
        {
            SkipSpaces(text, ref position);
            int start = position;

            if (position < text.Length && (text[position] == '"' || text[position] == '\''))
            {
                int closing = FindClosingQuote(text, position);
                if (closing < 0)
                    throw Error(line, "unterminated quoted string");

                position = closing + 1;
                return ParseScalar(text.Substring(start, closing - start + 1), line);
            }

            while (position < text.Length)
            {
                char c = text[position];
                if (c == ',' || c == ']' || c == '}' || (isKey && c == ':'))
                    break;

                position++;
            }

            return ParseScalar(text.Substring(start, position - start).Trim(), line);
        }

        private static void SkipSpaces(string text, ref int position)
        {
            while (position < text.Length && char.IsWhiteSpace(text[position]))
                position++;
        }

        /// <summary>
        /// Converts a scalar token: unquotes and unescapes quoted text; a plain empty value, <c>~</c> or
        /// <c>null</c> becomes <see langword="null"/>.
        /// </summary>
        private static string ParseScalar(string token, Line line)
        {
            if (token.Length >= 2 && token[0] == '\'' && token[token.Length - 1] == '\'')
                return token.Substring(1, token.Length - 2).Replace("''", "'");

            if (token.Length >= 2 && token[0] == '"' && token[token.Length - 1] == '"')
                return Unescape(token.Substring(1, token.Length - 2), line);

            return token.Length == 0 || token == "~" || token.Equals("null", StringComparison.OrdinalIgnoreCase) ? null : token;
        }

        private static string Unescape(string text, Line line)
        {
            if (text.IndexOf('\\') < 0)
                return text;

            StringBuilder builder = new(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != '\\' || i + 1 >= text.Length)
                {
                    builder.Append(c);
                    continue;
                }

                char escape = text[++i];
                switch (escape)
                {
                    case 'n': builder.Append('\n'); break;
                    case 't': builder.Append('\t'); break;
                    case 'r': builder.Append('\r'); break;
                    case '0': builder.Append('\0'); break;
                    case '"': builder.Append('"'); break;
                    case '\\': builder.Append('\\'); break;
                    case '/': builder.Append('/'); break;
                    case ' ': builder.Append(' '); break;
                    case 'u':
                    case 'x':
                    case 'U':
                        int length = escape == 'x' ? 2 : escape == 'u' ? 4 : 8;
                        if (i + length >= text.Length)
                            throw Error(line, "incomplete escape sequence");

                        int code = int.Parse(text.Substring(i + 1, length), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                        builder.Append(char.ConvertFromUtf32(code));
                        i += length;
                        break;
                    default:
                        throw Error(line, $"unknown escape sequence '\\{escape}'");
                }
            }

            return builder.ToString();
        }

        private static FormatException Error(Line line, string message) => new($"Line {line.Number + 1}: {message}.");

        private readonly struct Line
        {
            public Line(int number, int indent, string text, bool hasTabIndent)
            {
                Number = number;
                Indent = indent;
                Text = text;
                HasTabIndent = hasTabIndent;
            }

            /// <summary>
            /// Gets the zero-based index of the raw line.
            /// </summary>
            public int Number { get; }

            public int Indent { get; }

            public string Text { get; }

            public bool HasTabIndent { get; }
        }
    }
}
