using System;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Reads a SpriteSheetGen export.json: a uniform grid plus its frame rate, name and repeat setting.</summary>
    public static class ExportManifestParser
    {
        /// <summary>A grid manifest with a cell size and a column count: the shape of a SpriteSheetGen export.json.</summary>
        public static bool IsExportManifest(JsonValue json) => json.IsObject && json["frameWidth"].IsNumber && json["frameHeight"].IsNumber && json["columns"].IsNumber;

        public static SpriteSheet Parse(string json, ParseOptions options = null)
        {
            return Parse(Check.Object(JsonParser.Parse(json), Check.Json), options);
        }

        public static SpriteSheet Parse(JsonValue root, ParseOptions options = null)
        {
            JsonValue json = Check.Object(root, Check.Json);
            if (!IsExportManifest(json))
                throw new SheetException(SheetErrorCode.UnknownFormat, null, "Not a SpriteSheetGen export.json: expected numeric frameWidth, frameHeight and columns.");
            ParseOptions opts = options ?? new ParseOptions();
            opts.Validate();
            Context sheet = Check.Sheet;
            // settings.ends marks a one-off move (attack, jump) that does not repeat.
            JsonValue settings = json["settings"].IsObject ? json["settings"] : JsonValue.EmptyObject;
            string name = json["animationName"].IsString && json["animationName"].Text != "" ? json["animationName"].Text : "animation";
            var grid = new GridOptions
            {
                Columns = Check.Int32(json["columns"], sheet.At("columns"), 1),
                Rows = json.Has("rows") ? Check.Int32(json["rows"], sheet.At("rows"), 1) : 1,
                FrameCount = json.Has("frameCount") ? Check.Int32(json["frameCount"], sheet.At("frameCount"), 1) : null,
                CellWidth = Check.Int32(json["frameWidth"], sheet.At("frameWidth"), 1),
                CellHeight = Check.Int32(json["frameHeight"], sheet.At("frameHeight"), 1),
                Size = json.Has("width") && json.Has("height")
                    ? new SheetSize?(new SheetSize(Check.Int32(json["width"], sheet.At("width"), 1), Check.Int32(json["height"], sheet.At("height"), 1)))
                    : null,
                // export.json never names its image: the file ships next to sheet.png.
                Image = opts.Image,
                FramePrefix = name + "_",
                AnimationName = name,
                FrameRate = opts.FrameRate ?? Check.Positive(json["fps"], sheet.At("fps")),
                Loop = opts.Loop ?? !(settings["ends"].IsBool && settings["ends"].Bool),
                Pivot = opts.Pivot
            };
            return GridParser.Parse(grid, SheetErrorCode.InvalidSheet);
        }
    }
}
