// Toto 快跑 - minimal JSON reader/writer (engine independent).
// Unity's JsonUtility cannot read nested arrays such as [[x, z], ...], so the
// project uses this small, dependency-free implementation for map data and saves.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Toto.Sim
{
    public static class MiniJson
    {
        // ------------------------------------------------------------------ parse
        public static object Parse(string json)
        {
            if (json == null) throw new FormatException("JSON text is null");
            var p = new Parser(json);
            p.SkipWs();
            object value = p.ReadValue();
            p.SkipWs();
            if (!p.AtEnd) throw new FormatException("Unexpected trailing characters at " + p.Pos);
            return value;
        }

        private sealed class Parser
        {
            private readonly string _s;
            public int Pos;
            public Parser(string s) { _s = s; Pos = 0; if (_s.Length > 0 && _s[0] == '\uFEFF') Pos = 1; }
            public bool AtEnd { get { return Pos >= _s.Length; } }

            public void SkipWs()
            {
                while (Pos < _s.Length)
                {
                    char c = _s[Pos];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r') Pos++;
                    else break;
                }
            }

            private char Peek()
            {
                if (Pos >= _s.Length) throw new FormatException("Unexpected end of JSON");
                return _s[Pos];
            }

            public object ReadValue()
            {
                SkipWs();
                char c = Peek();
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ReadNumber();
                        throw new FormatException("Unexpected character '" + c + "' at " + Pos);
                }
            }

            private void Expect(string word)
            {
                if (string.CompareOrdinal(_s, Pos, word, 0, word.Length) != 0)
                    throw new FormatException("Expected '" + word + "' at " + Pos);
                Pos += word.Length;
            }

            private Dictionary<string, object> ReadObject()
            {
                var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                Pos++; // {
                SkipWs();
                if (Peek() == '}') { Pos++; return dict; }
                while (true)
                {
                    SkipWs();
                    if (Peek() != '"') throw new FormatException("Expected property name at " + Pos);
                    string key = ReadString();
                    SkipWs();
                    if (Peek() != ':') throw new FormatException("Expected ':' at " + Pos);
                    Pos++;
                    object v = ReadValue();
                    dict[key] = v;
                    SkipWs();
                    char c = Peek();
                    if (c == ',') { Pos++; continue; }
                    if (c == '}') { Pos++; return dict; }
                    throw new FormatException("Expected ',' or '}' at " + Pos);
                }
            }

            private List<object> ReadArray()
            {
                var list = new List<object>();
                Pos++; // [
                SkipWs();
                if (Peek() == ']') { Pos++; return list; }
                while (true)
                {
                    list.Add(ReadValue());
                    SkipWs();
                    char c = Peek();
                    if (c == ',') { Pos++; continue; }
                    if (c == ']') { Pos++; return list; }
                    throw new FormatException("Expected ',' or ']' at " + Pos);
                }
            }

            private string ReadString()
            {
                Pos++; // opening quote
                var sb = new StringBuilder();
                while (true)
                {
                    if (Pos >= _s.Length) throw new FormatException("Unterminated string");
                    char c = _s[Pos++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\') { sb.Append(c); continue; }
                    if (Pos >= _s.Length) throw new FormatException("Unterminated escape");
                    char e = _s[Pos++];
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
                        case 'u':
                            if (Pos + 4 > _s.Length) throw new FormatException("Bad unicode escape");
                            sb.Append((char)int.Parse(_s.Substring(Pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            Pos += 4;
                            break;
                        default: throw new FormatException("Bad escape \\" + e);
                    }
                }
            }

            private object ReadNumber()
            {
                int start = Pos;
                if (_s[Pos] == '-') Pos++;
                while (Pos < _s.Length)
                {
                    char c = _s[Pos];
                    if ((c >= '0' && c <= '9') || c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-') Pos++;
                    else break;
                }
                string num = _s.Substring(start, Pos - start);
                double d;
                if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    throw new FormatException("Bad number '" + num + "'");
                return d;
            }
        }

        // ------------------------------------------------------------------ write
        public static string Serialize(object value, bool pretty = true)
        {
            var sb = new StringBuilder();
            Write(sb, value, pretty, 0);
            return sb.ToString();
        }

        private static void Indent(StringBuilder sb, bool pretty, int depth)
        {
            if (!pretty) return;
            sb.Append('\n');
            sb.Append(' ', depth * 2);
        }

        private static void Write(StringBuilder sb, object v, bool pretty, int depth)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is string) { WriteString(sb, (string)v); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is double) { WriteNumber(sb, (double)v); return; }
            if (v is float) { WriteNumber(sb, (float)v); return; }
            if (v is int) { sb.Append(((int)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is long) { sb.Append(((long)v).ToString(CultureInfo.InvariantCulture)); return; }
            var dict = v as IDictionary<string, object>;
            if (dict != null)
            {
                sb.Append('{');
                bool first = true;
                foreach (var kv in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Indent(sb, pretty, depth + 1);
                    WriteString(sb, kv.Key);
                    sb.Append(pretty ? ": " : ":");
                    Write(sb, kv.Value, pretty, depth + 1);
                }
                if (!first) Indent(sb, pretty, depth);
                sb.Append('}');
                return;
            }
            var list = v as System.Collections.IEnumerable;
            if (list != null)
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in list)
                {
                    if (!first) sb.Append(pretty ? ", " : ",");
                    first = false;
                    Write(sb, item, pretty, depth + 1);
                }
                sb.Append(']');
                return;
            }
            WriteString(sb, Convert.ToString(v, CultureInfo.InvariantCulture));
        }

        private static void WriteNumber(StringBuilder sb, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) { sb.Append('0'); return; }
            if (Math.Abs(d - Math.Round(d)) < 1e-9 && Math.Abs(d) < 1e15)
                sb.Append(((long)Math.Round(d)).ToString(CultureInfo.InvariantCulture));
            else
                sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }

    /// <summary>Typed accessors for MiniJson trees.</summary>
    public static class JsonAccess
    {
        public static Dictionary<string, object> Obj(object o) { return o as Dictionary<string, object>; }
        public static List<object> Arr(object o) { return o as List<object>; }

        public static object Get(Dictionary<string, object> d, string key)
        {
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }

        public static string Str(Dictionary<string, object> d, string key, string fallback = "")
        {
            var v = Get(d, key);
            return v is string ? (string)v : (v == null ? fallback : Convert.ToString(v, CultureInfo.InvariantCulture));
        }

        public static double Num(Dictionary<string, object> d, string key, double fallback = 0)
        {
            var v = Get(d, key);
            if (v is double) return (double)v;
            if (v is string)
            {
                double r;
                if (double.TryParse((string)v, NumberStyles.Float, CultureInfo.InvariantCulture, out r)) return r;
            }
            return fallback;
        }

        public static int Int(Dictionary<string, object> d, string key, int fallback = 0)
        {
            var v = Get(d, key);
            if (v is double) return (int)Math.Round((double)v);
            return fallback;
        }

        public static bool Bool(Dictionary<string, object> d, string key, bool fallback = false)
        {
            var v = Get(d, key);
            return v is bool ? (bool)v : fallback;
        }

        public static List<string> StrList(Dictionary<string, object> d, string key)
        {
            var result = new List<string>();
            var arr = Arr(Get(d, key));
            if (arr == null) return result;
            foreach (var item in arr) if (item is string) result.Add((string)item);
            return result;
        }

        /// <summary>Reads [[x, z], ...] into a list of Vec2. Invalid entries are skipped.</summary>
        public static List<Vec2> Points(object o)
        {
            var result = new List<Vec2>();
            var arr = Arr(o);
            if (arr == null) return result;
            foreach (var item in arr)
            {
                var p = Arr(item);
                if (p == null || p.Count < 2 || !(p[0] is double) || !(p[1] is double)) continue;
                result.Add(new Vec2((double)p[0], (double)p[1]));
            }
            return result;
        }

        public static Vec2 Point(object o, Vec2 fallback)
        {
            var p = Arr(o);
            if (p == null || p.Count < 2 || !(p[0] is double) || !(p[1] is double)) return fallback;
            return new Vec2((double)p[0], (double)p[1]);
        }
    }
}
