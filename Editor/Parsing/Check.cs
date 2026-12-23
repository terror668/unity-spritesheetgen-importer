using System;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Checks that read typed values out of JSON, throwing SheetException with the value's path.</summary>
    public static class Check
    {
        public static readonly Context Sheet = new Context(SheetErrorCode.InvalidSheet);
        public static readonly Context Json = new Context(SheetErrorCode.InvalidJson);
        public static readonly Context Option = new Context(SheetErrorCode.InvalidOption);

        public static string Describe(JsonValue v) => JsonValue.Describe(v);

        public static JsonValue Object(JsonValue v, Context ctx)
        {
            if (!v.IsObject) throw ctx.Fail("must be an object, got " + Describe(v));
            return v;
        }

        public static JsonValue Array(JsonValue v, Context ctx)
        {
            if (!v.IsArray) throw ctx.Fail("must be an array, got " + Describe(v));
            return v;
        }

        public static string Text(JsonValue v, Context ctx, bool allowEmpty = false)
        {
            if (!v.IsString || (v.Text.Length == 0 && !allowEmpty)) throw ctx.Fail("must be a " + (allowEmpty ? "" : "non-empty ") + "string, got " + Describe(v));
            return v.Text;
        }

        public static bool Boolean(JsonValue v, Context ctx)
        {
            if (!v.IsBool) throw ctx.Fail("must be a boolean, got " + Describe(v));
            return v.Bool;
        }

        /// <summary>A finite number no smaller than min.</summary>
        public static double Number(JsonValue v, Context ctx, double min)
        {
            if (!v.IsNumber || double.IsNaN(v.Number) || double.IsInfinity(v.Number) || v.Number < min)
                throw ctx.Fail("must be a number ≥ " + min + ", got " + Describe(v));
            return v.Number;
        }

        /// <summary>A finite number above zero.</summary>
        public static double Positive(JsonValue v, Context ctx)
        {
            if (!v.IsNumber || double.IsNaN(v.Number) || double.IsInfinity(v.Number) || v.Number <= 0)
                throw ctx.Fail("must be a number > 0, got " + Describe(v));
            return v.Number;
        }

        /// <summary>A whole number no smaller than min.</summary>
        public static double Integer(JsonValue v, Context ctx, double min)
        {
            double n = Number(v, ctx, min);
            if (n != Math.Floor(n)) throw ctx.Fail("must be an integer ≥ " + min + ", got " + Describe(v));
            return n;
        }

        /// <summary>A whole number that fits a 32-bit integer.</summary>
        public static int Int32(JsonValue v, Context ctx, double min)
        {
            double n = Integer(v, ctx, min);
            if (n > int.MaxValue) throw ctx.Fail("must be no larger than " + int.MaxValue + ", got " + Describe(v));
            return (int)n;
        }

        public static SheetRect Rect(JsonValue v, Context ctx)
        {
            JsonValue r = Object(v, ctx);
            return new SheetRect(Number(r["x"], ctx.At("x"), 0), Number(r["y"], ctx.At("y"), 0), Number(r["w"], ctx.At("w"), 1), Number(r["h"], ctx.At("h"), 1));
        }

        public static SheetSize Size(JsonValue v, Context ctx)
        {
            JsonValue s = Object(v, ctx);
            return new SheetSize(Number(s["w"], ctx.At("w"), 1), Number(s["h"], ctx.At("h"), 1));
        }

        public static SheetPoint Point(JsonValue v, Context ctx)
        {
            JsonValue p = Object(v, ctx);
            return new SheetPoint(Finite(p["x"], ctx.At("x")), Finite(p["y"], ctx.At("y")));
        }

        static double Finite(JsonValue v, Context ctx)
        {
            if (!v.IsNumber || double.IsNaN(v.Number) || double.IsInfinity(v.Number)) throw ctx.Fail("must be a finite number, got " + Describe(v));
            return v.Number;
        }

        // The same checks for values the caller passes in code.

        public static string Text(string v, Context ctx, bool allowEmpty = false)
        {
            if (v == null || (v.Length == 0 && !allowEmpty)) throw ctx.Fail("must be a " + (allowEmpty ? "" : "non-empty ") + "string, got " + (v == null ? "null" : "\"\""));
            return v;
        }

        public static double Positive(double v, Context ctx)
        {
            if (double.IsNaN(v) || double.IsInfinity(v) || v <= 0) throw ctx.Fail("must be a number > 0, got " + JsonValue.NumberText(v));
            return v;
        }

        public static int Int(int v, Context ctx, int min)
        {
            if (v < min) throw ctx.Fail("must be an integer ≥ " + min + ", got " + v);
            return v;
        }

        public static SheetPoint Point(SheetPoint v, Context ctx)
        {
            Finite(v.X, ctx.At("x"));
            Finite(v.Y, ctx.At("y"));
            return v;
        }

        static double Finite(double v, Context ctx)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) throw ctx.Fail("must be a finite number, got " + JsonValue.NumberText(v));
            return v;
        }

        /// <summary>A pair given for both axes, or nothing, which means zero.</summary>
        public static SheetPoint WholePair(SheetPoint? v, Context ctx)
        {
            if (!v.HasValue) return new SheetPoint(0, 0);
            Int32(JsonValue.FromNumber(v.Value.X), ctx.At("x"), 0);
            Int32(JsonValue.FromNumber(v.Value.Y), ctx.At("y"), 0);
            return v.Value;
        }
    }
}
