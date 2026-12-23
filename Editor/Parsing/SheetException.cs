using System;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Why a sheet could not be read.</summary>
    public enum SheetErrorCode
    {
        /// <summary>The text is not JSON, or the document is not an object.</summary>
        InvalidJson,
        /// <summary>The object is JSON but not a recognised sheet format.</summary>
        UnknownFormat,
        /// <summary>A value in the sheet is missing or out of range; the message names it.</summary>
        InvalidSheet,
        /// <summary>A value passed by the caller (an options object) is out of range.</summary>
        InvalidOption
    }

    public sealed class SheetException : Exception
    {
        public SheetException(SheetErrorCode code, string path, string message)
            : base(path == null ? message : path + ": " + message)
        {
            Code = code;
            Path = path;
        }

        public SheetErrorCode Code { get; }

        /// <summary>Where the bad value sits, e.g. frames.hero.frame.w; null for whole-document errors.</summary>
        public string Path { get; }
    }

    /// <summary>Where a value comes from, so that an error can say frame "hero".frame.w: must be a number ≥ 1.</summary>
    public sealed class Context
    {
        public Context(SheetErrorCode code) : this(code, "value") { }

        public Context(SheetErrorCode code, string path)
        {
            Code = code;
            Path = path;
        }

        public SheetErrorCode Code { get; }

        public string Path { get; }

        /// <summary>The context of a child value, e.g. At("frame.w").</summary>
        public Context At(string child) => new Context(Code, Path == "value" ? child : Path + "." + child);

        /// <summary>The exception to throw for a failed check: throw ctx.Fail("...").</summary>
        public SheetException Fail(string message) => new SheetException(Code, Path == "value" ? null : Path, message);
    }
}
