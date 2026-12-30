using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MonsterMart.Core
{
    public enum JsonKind { Null, Bool, Number, String, Array, Object }

    /// <summary>
    /// Небольшой JSON без рефлексии: одинаково работает в редакторе, в IL2CPP-сборке и в тестах.
    /// Чтение отсутствующего или неподходящего поля возвращает значение по умолчанию, а не исключение.
    /// </summary>
    public sealed class JsonNode
    {
        private const int MaxDepth = 64;

        private readonly JsonKind _kind;
        private readonly bool _bool;
        private readonly string _text;
        private readonly List<JsonNode> _items;
        private readonly Dictionary<string, JsonNode> _fields;
        private readonly List<string> _order;

        private static readonly JsonNode NullNode = new JsonNode(JsonKind.Null, false, null);

        private JsonNode(JsonKind kind, bool flag, string text)
        {
            _kind = kind;
            _bool = flag;
            _text = text;
            if (kind == JsonKind.Array) _items = new List<JsonNode>();
            if (kind == JsonKind.Object)
            {
                _fields = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
                _order = new List<string>();
            }
        }

        public JsonKind Kind { get { return _kind; } }
        public bool IsNull { get { return _kind == JsonKind.Null; } }

        public static JsonNode Object() { return new JsonNode(JsonKind.Object, false, null); }
        public static JsonNode Array() { return new JsonNode(JsonKind.Array, false, null); }
        public static JsonNode Of(string v) { return v == null ? NullNode : new JsonNode(JsonKind.String, false, v); }
        public static JsonNode Of(bool v) { return new JsonNode(JsonKind.Bool, v, null); }
        public static JsonNode Of(long v) { return new JsonNode(JsonKind.Number, false, v.ToString(CultureInfo.InvariantCulture)); }

        public static JsonNode Of(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) v = 0d;
            return new JsonNode(JsonKind.Number, false, v.ToString("R", CultureInfo.InvariantCulture));
        }

        public static JsonNode Of(BigNumber v) { return Of(v.ToString()); }

        // ---------- запись ----------

        public JsonNode Set(string key, JsonNode value)
        {
            if (_kind != JsonKind.Object) throw new InvalidOperationException("Узел JSON не является объектом");
            if (!_fields.ContainsKey(key)) _order.Add(key);
            _fields[key] = value ?? NullNode;
            return this;
        }

        public JsonNode Set(string key, string v) { return Set(key, Of(v)); }
        public JsonNode Set(string key, bool v) { return Set(key, Of(v)); }
        public JsonNode Set(string key, int v) { return Set(key, Of((long)v)); }
        public JsonNode Set(string key, long v) { return Set(key, Of(v)); }
        public JsonNode Set(string key, double v) { return Set(key, Of(v)); }
        public JsonNode Set(string key, BigNumber v) { return Set(key, Of(v)); }

        public JsonNode Add(JsonNode value)
        {
            if (_kind != JsonKind.Array) throw new InvalidOperationException("Узел JSON не является массивом");
            _items.Add(value ?? NullNode);
            return this;
        }

        // ---------- чтение ----------

        public IList<JsonNode> Items
        {
            get { return _items ?? (IList<JsonNode>)System.Array.Empty<JsonNode>(); }
        }

        public IList<string> Keys
        {
            get { return _order ?? (IList<string>)System.Array.Empty<string>(); }
        }

        public bool Has(string key) { return _fields != null && _fields.ContainsKey(key); }

        public JsonNode this[string key]
        {
            get
            {
                JsonNode n;
                return _fields != null && _fields.TryGetValue(key, out n) ? n : NullNode;
            }
        }

        public string AsString(string fallback = "") { return _kind == JsonKind.String ? _text : fallback; }
        public bool AsBool(bool fallback = false) { return _kind == JsonKind.Bool ? _bool : fallback; }

        public double AsDouble(double fallback = 0d)
        {
            double v;
            return _kind == JsonKind.Number && double.TryParse(_text, NumberStyles.Float, CultureInfo.InvariantCulture, out v) &&
                   !double.IsNaN(v) && !double.IsInfinity(v)
                ? v
                : fallback;
        }

        public long AsLong(long fallback = 0L)
        {
            if (_kind != JsonKind.Number) return fallback;
            long v;
            if (long.TryParse(_text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v)) return v;
            double d = AsDouble(double.NaN);
            return double.IsNaN(d) || Math.Abs(d) > 9e18 ? fallback : (long)d;
        }

        public int AsInt(int fallback = 0)
        {
            long v = AsLong(fallback);
            return v > int.MaxValue ? int.MaxValue : v < int.MinValue ? int.MinValue : (int)v;
        }

        public BigNumber AsBig()
        {
            BigNumber v;
            return _kind == JsonKind.String && BigNumber.TryParse(_text, out v) ? v
                : _kind == JsonKind.Number ? BigNumber.FromDouble(AsDouble()) : BigNumber.Zero;
        }

        // ---------- текст ----------

        public override string ToString()
        {
            var sb = new StringBuilder(256);
            Write(sb);
            return sb.ToString();
        }

        private void Write(StringBuilder sb)
        {
            switch (_kind)
            {
                case JsonKind.Null: sb.Append("null"); break;
                case JsonKind.Bool: sb.Append(_bool ? "true" : "false"); break;
                case JsonKind.Number: sb.Append(_text); break;
                case JsonKind.String: WriteString(sb, _text); break;
                case JsonKind.Array:
                    sb.Append('[');
                    for (int i = 0; i < _items.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        _items[i].Write(sb);
                    }
                    sb.Append(']');
                    break;
                case JsonKind.Object:
                    sb.Append('{');
                    for (int i = 0; i < _order.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        WriteString(sb, _order[i]);
                        sb.Append(':');
                        _fields[_order[i]].Write(sb);
                    }
                    sb.Append('}');
                    break;
            }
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
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // ---------- разбор ----------

        public static bool TryParse(string text, out JsonNode node)
        {
            node = NullNode;
            if (string.IsNullOrEmpty(text)) return false;
            try
            {
                int pos = 0;
                JsonNode result = ParseValue(text, ref pos, 0);
                SkipSpace(text, ref pos);
                if (pos != text.Length) return false;
                node = result;
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static JsonNode ParseValue(string s, ref int p, int depth)
        {
            if (depth > MaxDepth) throw new FormatException("Слишком глубокая вложенность");
            SkipSpace(s, ref p);
            if (p >= s.Length) throw new FormatException("Неожиданный конец JSON");
            char c = s[p];
            if (c == '{') return ParseObject(s, ref p, depth);
            if (c == '[') return ParseArray(s, ref p, depth);
            if (c == '"') return Of(ParseString(s, ref p));
            if (Match(s, ref p, "true")) return Of(true);
            if (Match(s, ref p, "false")) return Of(false);
            if (Match(s, ref p, "null")) return NullNode;

            int start = p;
            while (p < s.Length && (char.IsDigit(s[p]) || s[p] == '-' || s[p] == '+' || s[p] == '.' || s[p] == 'e' || s[p] == 'E')) p++;
            if (p == start) throw new FormatException("Недопустимый символ");
            string num = s.Substring(start, p - start);
            double check;
            if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out check)) throw new FormatException("Неверное число");
            return new JsonNode(JsonKind.Number, false, num);
        }

        private static JsonNode ParseObject(string s, ref int p, int depth)
        {
            JsonNode node = Object();
            p++;
            SkipSpace(s, ref p);
            if (p < s.Length && s[p] == '}') { p++; return node; }
            while (true)
            {
                SkipSpace(s, ref p);
                if (p >= s.Length || s[p] != '"') throw new FormatException("Ожидалось имя поля");
                string key = ParseString(s, ref p);
                SkipSpace(s, ref p);
                if (p >= s.Length || s[p] != ':') throw new FormatException("Ожидалось двоеточие");
                p++;
                node.Set(key, ParseValue(s, ref p, depth + 1));
                SkipSpace(s, ref p);
                if (p >= s.Length) throw new FormatException("Объект не закрыт");
                if (s[p] == ',') { p++; continue; }
                if (s[p] == '}') { p++; return node; }
                throw new FormatException("Ожидалась запятая или скобка");
            }
        }

        private static JsonNode ParseArray(string s, ref int p, int depth)
        {
            JsonNode node = Array();
            p++;
            SkipSpace(s, ref p);
            if (p < s.Length && s[p] == ']') { p++; return node; }
            while (true)
            {
                node.Add(ParseValue(s, ref p, depth + 1));
                SkipSpace(s, ref p);
                if (p >= s.Length) throw new FormatException("Массив не закрыт");
                if (s[p] == ',') { p++; continue; }
                if (s[p] == ']') { p++; return node; }
                throw new FormatException("Ожидалась запятая или скобка");
            }
        }

        private static string ParseString(string s, ref int p)
        {
            var sb = new StringBuilder();
            p++;
            while (true)
            {
                if (p >= s.Length) throw new FormatException("Строка не закрыта");
                char c = s[p++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (p >= s.Length) throw new FormatException("Строка не закрыта");
                char esc = s[p++];
                switch (esc)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        int code;
                        if (p + 4 > s.Length || !int.TryParse(s.Substring(p, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            throw new FormatException("Неверная последовательность \\u");
                        sb.Append((char)code);
                        p += 4;
                        break;
                    default: sb.Append(esc); break;
                }
            }
        }

        private static bool Match(string s, ref int p, string word)
        {
            if (string.CompareOrdinal(s, p, word, 0, word.Length) != 0) return false;
            p += word.Length;
            return true;
        }

        private static void SkipSpace(string s, ref int p)
        {
            while (p < s.Length && (s[p] == ' ' || s[p] == '\t' || s[p] == '\n' || s[p] == '\r')) p++;
        }
    }
}
