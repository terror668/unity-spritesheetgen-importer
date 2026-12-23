using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpriteSheetGen.Importer.Parsing
{
    public enum JsonKind { Null, Bool, Number, String, Array, Object }

    /// <summary>A parsed JSON value. Objects keep the order of their keys.</summary>
    public sealed class JsonValue
    {
        public static readonly JsonValue Null = new JsonValue(JsonKind.Null, null, null);
        public static readonly JsonValue True = new JsonValue(JsonKind.Bool, true, null);
        public static readonly JsonValue False = new JsonValue(JsonKind.Bool, false, null);
        public static readonly JsonValue EmptyObject = new JsonValue(JsonKind.Object, new Dictionary<string, JsonValue>(), new List<string>());
        public static readonly JsonValue EmptyArray = new JsonValue(JsonKind.Array, new List<JsonValue>(), null);

        readonly object data;
        readonly List<string> keys;

        JsonValue(JsonKind kind, object data, List<string> keys)
        {
            Kind = kind;
            this.data = data;
            this.keys = keys;
        }

        public static JsonValue FromNumber(double value) => new JsonValue(JsonKind.Number, value, null);

        public static JsonValue FromString(string value) => new JsonValue(JsonKind.String, value, null);

        public static JsonValue FromBool(bool value) => value ? True : False;

        public static JsonValue FromArray(List<JsonValue> items) => new JsonValue(JsonKind.Array, items, null);

        public static JsonValue FromObject(Dictionary<string, JsonValue> members, List<string> keys) => new JsonValue(JsonKind.Object, members, keys);

        public JsonKind Kind { get; }

        public bool IsNull => Kind == JsonKind.Null;

        public bool IsBool => Kind == JsonKind.Bool;

        public bool IsNumber => Kind == JsonKind.Number;

        public bool IsString => Kind == JsonKind.String;

        public bool IsArray => Kind == JsonKind.Array;

        public bool IsObject => Kind == JsonKind.Object;

        public bool Bool => IsBool ? (bool)data : throw WrongKind("a boolean");

        public double Number => IsNumber ? (double)data : throw WrongKind("a number");

        public string Text => IsString ? (string)data : throw WrongKind("a string");

        public IReadOnlyList<JsonValue> Items => IsArray ? (List<JsonValue>)data : throw WrongKind("an array");

        public IReadOnlyList<string> Keys => IsObject ? keys : throw WrongKind("an object");

        public int Length => IsArray ? ((List<JsonValue>)data).Count : IsObject ? keys.Count : 0;

        public JsonValue this[int index] => Items[index];

        /// <summary>A member of an object; Null when absent, so Has() tells the two apart.</summary>
        public JsonValue this[string key]
        {
            get
            {
                JsonValue value;
                return TryGet(key, out value) ? value : Null;
            }
        }

        public bool TryGet(string key, out JsonValue value)
        {
            if (IsObject) return ((Dictionary<string, JsonValue>)data).TryGetValue(key, out value);
            value = null;
            return false;
        }

        public bool Has(string key) => IsObject && ((Dictionary<string, JsonValue>)data).ContainsKey(key);

        /// <summary>How a value is named in an error message: 0, true, "walk", an array, an object, null.</summary>
        public static string Describe(JsonValue v)
        {
            if (v.IsString)
            {
                string s = v.Text;
                return "\"" + (s.Length > 40 ? s.Substring(0, 40) + "…" : s) + "\"";
            }
            if (v.IsNumber) return NumberText(v.Number);
            if (v.IsBool) return v.Bool ? "true" : "false";
            if (v.IsNull) return "null";
            return v.IsArray ? "an array" : "an object";
        }

        public static string NumberText(double n)
        {
            if (double.IsNaN(n)) return "NaN";
            if (double.IsPositiveInfinity(n)) return "Infinity";
            if (double.IsNegativeInfinity(n)) return "-Infinity";
            return n.ToString("R", CultureInfo.InvariantCulture);
        }

        InvalidOperationException WrongKind(string what) => new InvalidOperationException("Not " + what + ": " + Describe(this));

        public override string ToString() => Describe(this);
    }
}
