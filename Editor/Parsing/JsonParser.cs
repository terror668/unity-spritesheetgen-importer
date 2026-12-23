using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>A small strict JSON reader (RFC 8259): no comments, no trailing commas.</summary>
    public static class JsonParser
    {
        const int MaxDepth = 128;

        public static JsonValue Parse(string text)
        {
            if (text == null) throw new SheetException(SheetErrorCode.InvalidJson, null, "No JSON text was given.");
            var cursor = new Cursor(text);
            if (cursor.Peek() == 0xFEFF) cursor.pos++; // byte-order mark: TextAsset.text keeps it
            cursor.SkipWhitespace();
            JsonValue value = cursor.Value(0);
            cursor.SkipWhitespace();
            if (cursor.pos != text.Length) throw cursor.Fail("unexpected " + cursor.DescribeChar());
            return value;
        }

        sealed class Cursor
        {
            readonly string s;
            internal int pos;

            internal Cursor(string s) { this.s = s; }

            internal int Peek() => pos < s.Length ? s[pos] : -1;

            internal string DescribeChar() => pos < s.Length ? "'" + s[pos] + "'" : "end of input";

            internal SheetException Fail(string message)
            {
                int line = 1, lineStart = 0;
                for (int i = 0; i < pos; i++)
                    if (s[i] == '\n') { line++; lineStart = i + 1; }
                return new SheetException(SheetErrorCode.InvalidJson, null, "Invalid JSON at line " + line + ", column " + (pos - lineStart + 1) + ": " + message);
            }

            internal void SkipWhitespace()
            {
                while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\t' || s[pos] == '\n' || s[pos] == '\r')) pos++;
            }

            internal JsonValue Value(int depth)
            {
                if (depth > MaxDepth) throw Fail("the document is nested more than " + MaxDepth + " levels deep");
                SkipWhitespace();
                int ch = Peek();
                if (ch == '{') return Object(depth);
                if (ch == '[') return Array(depth);
                if (ch == '"') return JsonValue.FromString(String());
                if (ch == 't') { Literal("true"); return JsonValue.True; }
                if (ch == 'f') { Literal("false"); return JsonValue.False; }
                if (ch == 'n') { Literal("null"); return JsonValue.Null; }
                if (ch == '-' || (ch >= '0' && ch <= '9')) return Number();
                throw Fail("expected a value, got " + DescribeChar());
            }

            JsonValue Object(int depth)
            {
                pos++;
                var members = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
                var keys = new List<string>();
                SkipWhitespace();
                if (Peek() == '}') { pos++; return JsonValue.FromObject(members, keys); }
                while (true)
                {
                    SkipWhitespace();
                    if (Peek() != '"') throw Fail("expected a string key, got " + DescribeChar());
                    string key = String();
                    SkipWhitespace();
                    if (Peek() != ':') throw Fail("expected ':', got " + DescribeChar());
                    pos++;
                    JsonValue value = Value(depth + 1);
                    if (!members.ContainsKey(key)) keys.Add(key);
                    members[key] = value; // the last one wins, like JSON.parse
                    SkipWhitespace();
                    int ch = Peek();
                    if (ch == ',') { pos++; continue; }
                    if (ch == '}') { pos++; return JsonValue.FromObject(members, keys); }
                    throw Fail("expected ',' or '}', got " + DescribeChar());
                }
            }

            JsonValue Array(int depth)
            {
                pos++;
                var items = new List<JsonValue>();
                SkipWhitespace();
                if (Peek() == ']') { pos++; return JsonValue.FromArray(items); }
                while (true)
                {
                    items.Add(Value(depth + 1));
                    SkipWhitespace();
                    int ch = Peek();
                    if (ch == ',') { pos++; continue; }
                    if (ch == ']') { pos++; return JsonValue.FromArray(items); }
                    throw Fail("expected ',' or ']', got " + DescribeChar());
                }
            }

            string String()
            {
                pos++;
                var sb = new StringBuilder();
                while (true)
                {
                    if (pos >= s.Length) throw Fail("unterminated string");
                    char ch = s[pos];
                    if (ch == '"') { pos++; return sb.ToString(); }
                    if (ch < 0x20) throw Fail("unescaped control character in a string");
                    if (ch != '\\') { sb.Append(ch); pos++; continue; }
                    pos++;
                    if (pos >= s.Length) throw Fail("unterminated escape sequence");
                    char e = s[pos++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u': sb.Append(Escape()); break;
                        default: throw Fail("invalid escape '\\" + e + "'");
                    }
                }
            }

            char Escape()
            {
                if (pos + 4 > s.Length) throw Fail("truncated \\u escape");
                int code = 0;
                for (int i = 0; i < 4; i++)
                {
                    int d = Hex(s[pos + i]);
                    if (d < 0) throw Fail("invalid \\u escape");
                    code = code * 16 + d;
                }
                pos += 4;
                return (char)code; // UTF-16 units pass through, which is how .NET stores strings
            }

            JsonValue Number()
            {
                int start = pos;
                if (Peek() == '-') pos++;
                if (Peek() == '0') pos++;
                else if (Peek() >= '1' && Peek() <= '9') { while (Peek() >= '0' && Peek() <= '9') pos++; }
                else throw Fail("invalid number");
                if (Peek() == '.')
                {
                    pos++;
                    if (Peek() < '0' || Peek() > '9') throw Fail("a digit must follow the decimal point");
                    while (Peek() >= '0' && Peek() <= '9') pos++;
                }
                if (Peek() == 'e' || Peek() == 'E')
                {
                    pos++;
                    if (Peek() == '+' || Peek() == '-') pos++;
                    if (Peek() < '0' || Peek() > '9') throw Fail("a digit must follow the exponent sign");
                    while (Peek() >= '0' && Peek() <= '9') pos++;
                }
                double value;
                if (!double.TryParse(s.Substring(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value) || double.IsInfinity(value))
                    throw Fail("number is too large");
                return JsonValue.FromNumber(value);
            }

            void Literal(string word)
            {
                if (string.CompareOrdinal(s, pos, word, 0, word.Length) != 0) throw Fail("invalid literal");
                pos += word.Length;
            }
        }

        static int Hex(char c) => c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;
    }
}
