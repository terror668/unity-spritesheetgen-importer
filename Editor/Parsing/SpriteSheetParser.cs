namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Detects the format of a sheet and hands it to the right parser.</summary>
    public static class SpriteSheetParser
    {
        public static SpriteSheet Parse(string json, ParseOptions options = null)
        {
            return Parse(JsonParser.Parse(json), options);
        }

        public static SpriteSheet Parse(JsonValue root, ParseOptions options = null)
        {
            JsonValue json = Check.Object(root, Check.Json);
            if (ExportManifestParser.IsExportManifest(json)) return ExportManifestParser.Parse(json, options);
            if (json.Has("frames") || json.Has("textures")) return TexturePackerParser.Parse(json, options);
            throw new SheetException(
                SheetErrorCode.UnknownFormat,
                null,
                "Not a sprite sheet: expected TexturePacker JSON (a \"frames\" object or array) or a SpriteSheetGen export.json (frameWidth, frameHeight, columns).");
        }
    }
}
