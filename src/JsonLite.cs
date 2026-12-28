using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CapyCursor
{
    internal enum JsonKind
    {
        Null = 0,
        Bool = 1,
        Number = 2,
        String = 3,
        Array = 4,
        Object = 5
    }

    // Zero-dependency strict JSON parser & builder for nested HiveNex RPC envelopes and SSE events.
    internal sealed class JsonValue
    {
        static readonly JsonValue NullSingleton = new JsonValue { Kind = JsonKind.Null };
        static readonly JsonValue TrueSingleton = new JsonValue { Kind = JsonKind.Bool, BoolVal = true };
        static readonly JsonValue FalseSingleton = new JsonValue { Kind = JsonKind.Bool, BoolVal = false };
        const string HexDigits = "0123456789abcdef";

        public JsonKind Kind;
        public bool BoolVal;
        public double NumVal;
        public string StrVal;
        public List<JsonValue> ArrVal;
        public Dictionary<string, JsonValue> ObjVal;

        public static JsonValue Null() { return NullSingleton; }
        public static JsonValue FromBool(bool b) { return b ? TrueSingleton : FalseSingleton; }
        public static JsonValue FromNumber(double n) { return new JsonValue { Kind = JsonKind.Number, NumVal = n }; }
        public static JsonValue FromString(string s) { return new JsonValue { Kind = JsonKind.String, StrVal = s ?? "" }; }
        public static JsonValue Array() { return new JsonValue { Kind = JsonKind.Array, ArrVal = new List<JsonValue>() }; }
        public static JsonValue Object() { return new JsonValue { Kind = JsonKind.Object, ObjVal = new Dictionary<string, JsonValue>(StringComparer.Ordinal) }; }

        public JsonValue Set(string key, JsonValue val)
        {
            if (Kind != JsonKind.Object) { Kind = JsonKind.Object; ObjVal = new Dictionary<string, JsonValue>(StringComparer.Ordinal); }
            ObjVal[key] = val ?? NullSingleton;
            return this;
        }

        public JsonValue Set(string key, string val) { return Set(key, val == null ? NullSingleton : FromString(val)); }
        public JsonValue Set(string key, bool val) { return Set(key, FromBool(val)); }
        public JsonValue Set(string key, double val) { return Set(key, FromNumber(val)); }

        public JsonValue Add(JsonValue item)
        {
            if (Kind != JsonKind.Array) { Kind = JsonKind.Array; ArrVal = new List<JsonValue>(); }
            ArrVal.Add(item ?? NullSingleton);
            return this;
        }

        public JsonValue Get(string key)
        {
            if (Kind != JsonKind.Object || ObjVal == null || key == null) return null;
            JsonValue v;
            return ObjVal.TryGetValue(key, out v) ? v : null;
        }

        public JsonValue GetObject(string key)
        {
            JsonValue v = Get(key);
            return (v != null && v.Kind == JsonKind.Object) ? v : null;
        }

        public string GetString(string key, string fallback)
        {
            JsonValue v = Get(key);
            if (v == null || v.Kind == JsonKind.Null) return fallback;
            if (v.Kind == JsonKind.String) return v.StrVal ?? fallback;
            if (v.Kind == JsonKind.Number) return v.NumVal.ToString(CultureInfo.InvariantCulture);
            if (v.Kind == JsonKind.Bool) return v.BoolVal ? "true" : "false";
            return fallback;
        }

        public string GetString(string key) { return GetString(key, ""); }

        public bool GetBool(string key, bool fallback)
        {
            JsonValue v = Get(key);
            return (v != null && v.Kind == JsonKind.Bool) ? v.BoolVal : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            JsonValue v = Get(key);
            return (v != null && v.Kind == JsonKind.Number) ? (int)Math.Round(v.NumVal) : fallback;
        }

        public double GetDouble(string key, double fallback)
        {
            JsonValue v = Get(key);
            return (v != null && v.Kind == JsonKind.Number) ? v.NumVal : fallback;
        }

        public List<JsonValue> GetArray(string key)
        {
            JsonValue v = Get(key);
            return (v != null && v.Kind == JsonKind.Array && v.ArrVal != null) ? v.ArrVal : null;
        }

        public List<string> GetStringList(string key)
        {
            List<JsonValue> arr = GetArray(key);
            List<string> list = new List<string>(arr != null ? arr.Count : 0);
            if (arr == null) return list;
            for (int i = 0; i < arr.Count; i++)
            {
                JsonValue item = arr[i];
                if (item != null && item.Kind == JsonKind.String && !string.IsNullOrWhiteSpace(item.StrVal))
                    list.Add(item.StrVal.Trim());
            }
            return list;
        }

        public string ToJson()
        {
            StringBuilder sb = new StringBuilder(192);
            WriteTo(sb);
            return sb.ToString();
        }

        void WriteTo(StringBuilder sb)
        {
            switch (Kind)
            {
                case JsonKind.Null:
                    sb.Append("null");
                    break;
                case JsonKind.Bool:
                    sb.Append(BoolVal ? "true" : "false");
                    break;
                case JsonKind.Number:
                    if (double.IsNaN(NumVal) || double.IsInfinity(NumVal)) sb.Append('0');
                    else sb.Append(NumVal.ToString(CultureInfo.InvariantCulture));
                    break;
                case JsonKind.String:
                    sb.Append('"');
                    AppendEscaped(sb, StrVal ?? "");
                    sb.Append('"');
                    break;
                case JsonKind.Array:
                    sb.Append('[');
                    if (ArrVal != null)
                    {
                        for (int i = 0; i < ArrVal.Count; i++)
                        {
                            if (i > 0) sb.Append(',');
                            JsonValue item = ArrVal[i];
                            if (item == null) sb.Append("null");
                            else item.WriteTo(sb);
                        }
                    }
                    sb.Append(']');
                    break;
                case JsonKind.Object:
                    sb.Append('{');
                    if (ObjVal != null)
                    {
                        bool first = true;
                        foreach (KeyValuePair<string, JsonValue> kv in ObjVal)
                        {
                            if (!first) sb.Append(',');
                            first = false;
                            sb.Append('"');
                            AppendEscaped(sb, kv.Key);
                            sb.Append("\":");
                            if (kv.Value == null) sb.Append("null");
                            else kv.Value.WriteTo(sb);
                        }
                    }
                    sb.Append('}');
                    break;
            }
        }

        public static void AppendEscaped(StringBuilder sb, string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            int segStart = 0;
            int len = s.Length;
            for (int i = 0; i < len; i++)
            {
                char c = s[i];
                if (c >= 0x20 && c != '"' && c != '\\') continue;
                if (i > segStart) sb.Append(s, segStart, i - segStart);
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        int code = c;
                        sb.Append("\\u00");
                        sb.Append(HexDigits[(code >> 4) & 0xF]);
                        sb.Append(HexDigits[code & 0xF]);
                        break;
                }
                segStart = i + 1;
            }
            if (segStart == 0) sb.Append(s);
            else if (segStart < len) sb.Append(s, segStart, len - segStart);
        }

        public static JsonValue Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            int idx = 0;
            try { return ParseValue(text, ref idx, 0); }
            catch { return null; }
        }

        static void SkipWs(string s, ref int i)
        {
            int len = s.Length;
            while (i < len)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') i++;
                else break;
            }
        }

        static JsonValue ParseValue(string s, ref int i, int depth)
        {
            if (depth > 64) return NullSingleton;
            SkipWs(s, ref i);
            int len = s.Length;
            if (i >= len) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i, depth + 1);
            if (c == '[') return ParseArray(s, ref i, depth + 1);
            if (c == '"') return FromString(ParseStringAt(s, ref i));
            if (c == 't' && i + 4 <= len && s[i + 1] == 'r' && s[i + 2] == 'u' && s[i + 3] == 'e')
            {
                i += 4;
                return TrueSingleton;
            }
            if (c == 'f' && i + 5 <= len && s[i + 1] == 'a' && s[i + 2] == 'l' && s[i + 3] == 's' && s[i + 4] == 'e')
            {
                i += 5;
                return FalseSingleton;
            }
            if (c == 'n' && i + 4 <= len && s[i + 1] == 'u' && s[i + 2] == 'l' && s[i + 3] == 'l')
            {
                i += 4;
                return NullSingleton;
            }
            if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber(s, ref i);
            return null;
        }

        static JsonValue ParseObject(string s, ref int i, int depth)
        {
            i++; // skip '{'
            JsonValue obj = Object();
            SkipWs(s, ref i);
            int len = s.Length;
            if (i < len && s[i] == '}') { i++; return obj; }
            while (i < len)
            {
                SkipWs(s, ref i);
                if (i >= len || s[i] != '"') break;
                string key = ParseStringAt(s, ref i);
                SkipWs(s, ref i);
                if (i >= len || s[i] != ':') break;
                i++;
                obj.ObjVal[key] = ParseValue(s, ref i, depth) ?? NullSingleton;
                SkipWs(s, ref i);
                if (i < len && s[i] == ',') { i++; continue; }
                if (i < len && s[i] == '}') { i++; break; }
                break;
            }
            return obj;
        }

        static JsonValue ParseArray(string s, ref int i, int depth)
        {
            i++; // skip '['
            JsonValue arr = Array();
            SkipWs(s, ref i);
            int len = s.Length;
            if (i < len && s[i] == ']') { i++; return arr; }
            while (i < len)
            {
                JsonValue item = ParseValue(s, ref i, depth);
                if (item == null) break;
                arr.ArrVal.Add(item);
                SkipWs(s, ref i);
                if (i < len && s[i] == ',') { i++; continue; }
                if (i < len && s[i] == ']') { i++; break; }
                break;
            }
            return arr;
        }

        // Fast zero-StringBuilder string unescaper (expects s[i] == '"', advances i past closing '"').
        internal static string ParseStringAt(string s, ref int i)
        {
            i++; // skip '"'
            int len = s.Length;
            int segStart = i;
            StringBuilder sb = null;

            while (i < len)
            {
                char c = s[i++];
                if (c == '"')
                {
                    if (sb == null) return s.Substring(segStart, i - 1 - segStart);
                    if (i - 1 > segStart) sb.Append(s, segStart, i - 1 - segStart);
                    return sb.ToString();
                }
                if (c == '\\' && i < len)
                {
                    if (sb == null) sb = new StringBuilder(Math.Max(16, (i - segStart) * 2));
                    if (i - 1 > segStart) sb.Append(s, segStart, i - 1 - segStart);
                    char esc = s[i++];
                    switch (esc)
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
                            if (i + 4 <= len)
                            {
                                int code = TryParseHex4(s, i);
                                if (code >= 0)
                                {
                                    sb.Append((char)code);
                                    i += 4;
                                }
                            }
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                    segStart = i;
                }
            }
            if (sb == null) return s.Substring(segStart, len - segStart);
            if (len > segStart) sb.Append(s, segStart, len - segStart);
            return sb.ToString();
        }

        static int TryParseHex4(string s, int offset)
        {
            int val = 0;
            for (int k = 0; k < 4; k++)
            {
                char c = s[offset + k];
                int d;
                if (c >= '0' && c <= '9') d = c - '0';
                else if (c >= 'a' && c <= 'f') d = c - 'a' + 10;
                else if (c >= 'A' && c <= 'F') d = c - 'A' + 10;
                else return -1;
                val = (val << 4) | d;
            }
            return val;
        }

        static JsonValue ParseNumber(string s, ref int i)
        {
            int len = s.Length;
            int start = i;
            bool neg = false;
            if (i < len && s[i] == '-') { neg = true; i++; }

            long intAcc = 0;
            int digits = 0;
            while (i < len && s[i] >= '0' && s[i] <= '9')
            {
                if (digits < 15) intAcc = intAcc * 10 + (s[i] - '0');
                digits++;
                i++;
            }

            bool isFloat = false;
            if (i < len && s[i] == '.')
            {
                isFloat = true;
                i++;
                while (i < len && s[i] >= '0' && s[i] <= '9') i++;
            }
            if (i < len && (s[i] == 'e' || s[i] == 'E'))
            {
                isFloat = true;
                i++;
                if (i < len && (s[i] == '+' || s[i] == '-')) i++;
                while (i < len && s[i] >= '0' && s[i] <= '9') i++;
            }

            if (!isFloat && digits > 0 && digits <= 15)
                return FromNumber(neg ? -(double)intAcc : (double)intAcc);

            double d;
            if (!double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) d = 0;
            return FromNumber(d);
        }
    }
}
