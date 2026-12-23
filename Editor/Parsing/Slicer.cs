using System;
using System.Collections.Generic;
using System.Linq;

namespace SpriteSheetGen.Importer.Parsing
{
    public sealed class SlicerOptions
    {
        public bool SortFrames { get; set; }

        /// <summary>Pivot (0..1, origin top-left) for frames whose source has none, e.g. (0.5, 1) for a character's feet.</summary>
        public SheetPoint? DefaultPivot { get; set; }
    }

    /// <summary>One sprite as Unity will store it.</summary>
    public sealed class SlicedSprite
    {
        public SlicedSprite(string name, SheetRect rect, bool hasPivot, SheetPoint pivot)
        {
            Name = name;
            Rect = rect;
            HasPivot = hasPivot;
            Pivot = pivot;
        }

        public string Name { get; }

        /// <summary>Rectangle in the texture the way Unity stores it: origin bottom-left, y up.</summary>
        public SheetRect Rect { get; }

        public bool HasPivot { get; }

        /// <summary>Pivot normalised inside Rect, origin bottom-left (Unity's way).</summary>
        public SheetPoint Pivot { get; }
    }

    public sealed class SlicePlan
    {
        public SlicePlan(List<SlicedSprite> sprites, List<string> skipped)
        {
            Sprites = sprites;
            Skipped = skipped;
        }

        public IReadOnlyList<SlicedSprite> Sprites { get; }

        /// <summary>Frames the source packed rotated: Unity cannot store rotated sprites, so they are left out.</summary>
        public IReadOnlyList<string> Skipped { get; }
    }

    /// <summary>Turns a parsed sheet into sprites for a texture of a given size, in Unity's coordinate system.</summary>
    public static class Slicer
    {
        public static SlicePlan Plan(SpriteSheet sheet, double textureWidth, double textureHeight, SlicerOptions options = null)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            options = options ?? new SlicerOptions();
            if (options.DefaultPivot.HasValue) Check.Point(options.DefaultPivot.Value, Check.Option.At("DefaultPivot"));
            IEnumerable<SheetFrame> frames = sheet.Frames;
            if (options.SortFrames) frames = frames.OrderBy(f => f.Name, Comparer<string>.Create(FrameNameOrder.Compare));
            var sprites = new List<SlicedSprite>();
            var skipped = new List<string>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (SheetFrame frame in frames)
            {
                if (frame.Rotated)
                {
                    skipped.Add(frame.Name);
                    continue;
                }
                if (frame.Frame.X + frame.Frame.W > textureWidth || frame.Frame.Y + frame.Frame.H > textureHeight)
                    throw Check.Sheet.At("frames[\"" + frame.Name + "\"]").Fail("extends outside the " + JsonValue.NumberText(textureWidth) + "×" + JsonValue.NumberText(textureHeight) + " texture");
                string name = SpriteNaming.ToSpriteName(frame.Name);
                if (!names.Add(name)) throw Check.Sheet.At("frames").Fail("two frames map to the sprite name \"" + name + "\"");
                // JSON measures y from the top, Unity from the bottom.
                SheetRect rect = new SheetRect(frame.Frame.X, textureHeight - frame.Frame.Y - frame.Frame.H, frame.Frame.W, frame.Frame.H);
                SheetPoint? pivot = frame.Pivot ?? options.DefaultPivot;
                sprites.Add(pivot.HasValue
                    ? new SlicedSprite(name, rect, true, new SheetPoint(pivot.Value.X, 1 - pivot.Value.Y))
                    : new SlicedSprite(name, rect, false, default(SheetPoint)));
            }
            return new SlicePlan(sprites, skipped);
        }
    }
}
