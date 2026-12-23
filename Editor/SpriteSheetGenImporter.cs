using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpriteSheetGen.Importer.Parsing;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SpriteSheetGen.Importer
{
    /// <summary>Settings that change how a sheet is applied to a texture.</summary>
    public sealed class ImportOptions
    {
        /// <summary>Point filter, no mipmaps, no compression: the usual pixel-art setup.</summary>
        public bool PixelPerfect { get; set; }

        /// <summary>Order frames by name (digit runs compared as numbers) instead of source order.</summary>
        public bool SortFrames { get; set; }

        /// <summary>Pivot (0..1, origin top-left like the JSON) for frames without their own, e.g. (0.5, 1) for a character's feet.</summary>
        public Vector2? DefaultPivot { get; set; }

        /// <summary>Sprite pixels per unit; null keeps the texture's setting.</summary>
        public float? PixelsPerUnit { get; set; }

        internal SheetPoint? Pivot => DefaultPivot.HasValue ? new SheetPoint(DefaultPivot.Value.x, DefaultPivot.Value.y) : (SheetPoint?)null;
    }

    public sealed class SliceResult
    {
        internal SliceResult(string texturePath, int applied, string[] skippedRotated)
        {
            TexturePath = texturePath;
            Applied = applied;
            SkippedRotated = skippedRotated;
        }

        /// <summary>Project path of the texture, e.g. Assets/Art/hero.png.</summary>
        public string TexturePath { get; }

        public int Applied { get; }

        /// <summary>Frames packed rotated: Unity cannot store rotated sprites, so they were left out.</summary>
        public IReadOnlyList<string> SkippedRotated { get; }
    }

    /// <summary>Applies sprite sheet JSON to Unity textures through the Sprite Editor data provider.</summary>
    public static class SpriteSheetGenImporter
    {
        public const string Version = "1.0.0";

        public static SpriteSheet LoadSheet(string jsonAssetPath)
        {
            TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonAssetPath);
            if (asset == null) throw new ArgumentException("No TextAsset at '" + jsonAssetPath + "'.", nameof(jsonAssetPath));
            return SpriteSheetParser.Parse(asset.text);
        }

        /// <summary>Parses JSON text (any supported format) and slices the texture with it.</summary>
        public static SliceResult ApplyJson(Texture2D texture, string json, ImportOptions options = null)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            return Apply(texture, SpriteSheetParser.Parse(json), options);
        }

        /// <summary>Slices the texture as a uniform grid.</summary>
        public static SliceResult ApplyGrid(Texture2D texture, GridOptions grid, ImportOptions options = null)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            return Apply(texture, GridParser.Parse(grid), options);
        }

        public static SliceResult Apply(Texture2D texture, SpriteSheet sheet, ImportOptions options = null)
        {
            if (texture == null) throw new ArgumentNullException(nameof(texture));
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            string path = AssetDatabase.GetAssetPath(texture);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new ArgumentException("'" + texture.name + "' is not a texture imported from a file under Assets or Packages.", nameof(texture));
            return ApplyToImporter(path, importer, sheet, options ?? new ImportOptions(), texture, true);
        }

        /// <summary>The JSON that describes a texture: its sibling named like it (hero.png and hero.json), else export.json; null when there is none.</summary>
        public static string FindSiblingJson(string textureAssetPath)
        {
            string folder = Path.GetDirectoryName(textureAssetPath).Replace('\\', '/');
            string candidate = folder + "/" + Path.GetFileNameWithoutExtension(textureAssetPath) + ".json";
            if (File.Exists(ToSystemPath(candidate))) return candidate;
            candidate = folder + "/export.json";
            return File.Exists(ToSystemPath(candidate)) ? candidate : null;
        }

        internal static string ToSystemPath(string assetPath) => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath));

        internal static string LoadText(string assetPath) => File.ReadAllText(ToSystemPath(assetPath));

        /// <summary>
        /// Size of the source image: read from the PNG header when there is one, else what the sheet declares,
        /// else the imported texture. Sprite data must use the source size, not the size after Max Size.
        /// </summary>
        internal static SheetSize? SourceSize(string texturePath, SpriteSheet sheet, Texture2D imported)
        {
            int w, h;
            using (FileStream stream = File.OpenRead(ToSystemPath(texturePath)))
                if (PngSize.TryRead(stream, out w, out h)) return new SheetSize(w, h);
            return sheet.Meta.Size ?? (imported != null ? new SheetSize(imported.width, imported.height) : (SheetSize?)null);
        }

        /// <summary>Whether the sheet is the description of this image file: it names the file and matches its size. What automatic import requires.</summary>
        internal static bool Describes(string texturePath, SpriteSheet sheet)
        {
            SheetSize? size = SourceSize(texturePath, sheet, null);
            return size.HasValue && SheetBinder.Binds(sheet, Path.GetFileName(texturePath), size.Value.W, size.Value.H);
        }

        internal static SliceResult ApplyToImporter(string texturePath, TextureImporter importer, SpriteSheet sheet, ImportOptions options, Texture2D imported, bool reimport)
        {
            SheetSize? size = SourceSize(texturePath, sheet, imported);
            if (!size.HasValue)
                throw new SheetException(SheetErrorCode.InvalidSheet, null, "Cannot tell the size of '" + Path.GetFileName(texturePath) + "' (not a PNG, and the sheet declares no size); add meta.size to the JSON.");
            SheetBinder.CheckSize(sheet, size.Value.W, size.Value.H);
            if (size.Value.W > importer.maxTextureSize || size.Value.H > importer.maxTextureSize)
                Debug.LogWarning("SpriteSheetGen Importer: " + Path.GetFileName(texturePath) + " is " + size.Value + " but its Max Size is " + importer.maxTextureSize + ", so its sprites will be downscaled. Raise Max Size on the texture if that is not wanted.");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            if (options.PixelsPerUnit.HasValue) importer.spritePixelsPerUnit = options.PixelsPerUnit.Value;
            if (options.PixelPerfect)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            ISpriteFrameEditCapability edit = provider.GetDataProvider<ISpriteFrameEditCapability>();
            if (edit == null || !edit.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite))
                throw new NotSupportedException("'" + texturePath + "' is imported by an importer that cannot create sprites.");

            // A sprite that keeps its name keeps its ID, and so the references to it in scenes and clips.
            var ids = new Dictionary<string, GUID>();
            foreach (SpriteRect existing in provider.GetSpriteRects() ?? new SpriteRect[0])
                if (!string.IsNullOrEmpty(existing.name)) ids[existing.name] = existing.spriteID;

            SlicePlan plan = Slicer.Plan(sheet, size.Value.W, size.Value.H, new SlicerOptions { SortFrames = options.SortFrames, DefaultPivot = options.Pivot });
            var rects = new List<SpriteRect>(plan.Sprites.Count);
            var pairs = new List<SpriteNameFileIdPair>(plan.Sprites.Count);
            foreach (SlicedSprite sprite in plan.Sprites)
            {
                GUID id;
                if (!ids.TryGetValue(sprite.Name, out id)) id = GUID.Generate();
                var rect = new SpriteRect
                {
                    name = sprite.Name,
                    spriteID = id,
                    rect = new Rect((float)sprite.Rect.X, (float)sprite.Rect.Y, (float)sprite.Rect.W, (float)sprite.Rect.H),
                    border = Vector4.zero,
                    alignment = SpriteAlignment.Center
                };
                if (sprite.HasPivot)
                {
                    rect.alignment = SpriteAlignment.Custom;
                    rect.pivot = new Vector2((float)sprite.Pivot.X, (float)sprite.Pivot.Y);
                }
                rects.Add(rect);
                pairs.Add(new SpriteNameFileIdPair(sprite.Name, id));
            }
            provider.SetSpriteRects(rects.ToArray());
            // Unity 2021.2+ keeps the name → file ID table separately; it is what keeps references stable across a re-slice.
            ISpriteNameFileIdDataProvider nameFileIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIds != null) nameFileIds.SetNameFileIdPairs(pairs);
            provider.Apply();
            if (reimport) importer.SaveAndReimport();
            if (plan.Skipped.Count > 0)
                Debug.LogWarning("SpriteSheetGen Importer: " + plan.Skipped.Count + " frame(s) of " + texturePath + " are packed rotated and were not sliced, Unity cannot store rotated sprites: " + string.Join(", ", plan.Skipped) + ". Turn rotation off in the packer.");
            return new SliceResult(texturePath, rects.Count, plan.Skipped.ToArray());
        }

        [MenuItem("Assets/SpriteSheetGen/Apply JSON to Texture", true, 2000)]
        static bool ValidateApplyJson() => SelectedTextures().Length == 1 && SelectedJson().Length == 1;

        [MenuItem("Assets/SpriteSheetGen/Apply JSON to Texture", false, 2000)]
        static void ApplyJsonToTexture()
        {
            SliceResult result = ApplyJson(SelectedTextures()[0], SelectedJson()[0].text);
            Debug.Log("SpriteSheetGen Importer: " + result.Applied + " sprite(s) sliced in " + result.TexturePath + ".");
        }

        [MenuItem("Assets/SpriteSheetGen/Slice from JSON next to texture", true, 2001)]
        static bool ValidateSliceSiblings() => SelectedTextures().Length > 0;

        [MenuItem("Assets/SpriteSheetGen/Slice from JSON next to texture", false, 2001)]
        static void SliceFromSiblings()
        {
            foreach (Texture2D texture in SelectedTextures())
            {
                string path = AssetDatabase.GetAssetPath(texture);
                string jsonPath = FindSiblingJson(path);
                if (jsonPath == null)
                {
                    Debug.LogWarning("SpriteSheetGen Importer: no '" + Path.GetFileNameWithoutExtension(path) + ".json' or 'export.json' next to " + path + ".");
                    continue;
                }
                SliceResult result = ApplyJson(texture, LoadText(jsonPath));
                Debug.Log("SpriteSheetGen Importer: " + result.Applied + " sprite(s) sliced in " + path + " from " + jsonPath + ".");
            }
        }

        static Texture2D[] SelectedTextures() => Selection.objects.OfType<Texture2D>().Where(t => !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(t))).ToArray();

        static TextAsset[] SelectedJson() => Selection.objects.OfType<TextAsset>().Where(t => string.Equals(Path.GetExtension(AssetDatabase.GetAssetPath(t)), ".json", StringComparison.OrdinalIgnoreCase)).ToArray();
    }
}
