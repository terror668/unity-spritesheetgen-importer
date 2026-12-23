using SpriteSheetGen.Importer.Parsing;
using UnityEditor;
using UnityEngine;

namespace SpriteSheetGen.Importer
{
    /// <summary>Slices a texture on import when the JSON next to it is its sheet.</summary>
    internal sealed class SpriteSheetPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var importer = assetImporter as TextureImporter;
            if (importer == null) return;
            string jsonPath = SpriteSheetGenImporter.FindSiblingJson(assetPath);
            if (jsonPath == null) return;
            SpriteSheet sheet;
            try
            {
                sheet = SpriteSheetParser.Parse(SpriteSheetGenImporter.LoadText(jsonPath));
            }
            catch (SheetException e)
            {
                Debug.LogWarning("SpriteSheetGen Importer: " + jsonPath + " is not a sprite sheet this importer reads, so " + assetPath + " was left alone. " + e.Message);
                return;
            }
            // Only a sheet that names this very image, and matches its size, is applied; other JSON is left alone.
            if (!SpriteSheetGenImporter.Describes(assetPath, sheet)) return;
            SpriteSheetGenImporter.ApplyToImporter(assetPath, importer, sheet, new ImportOptions(), null, false);
        }
    }
}
