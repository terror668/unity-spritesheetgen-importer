using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>How a uniform grid of frames is laid out in a sheet image.</summary>
    public sealed class GridOptions
    {
        public int Columns { get; set; }

        /// <summary>Rows in the grid. Default 1.</summary>
        public int Rows { get; set; } = 1;

        /// <summary>Frames to cut, read left-to-right then top-to-bottom. Default: every cell.</summary>
        public int? FrameCount { get; set; }

        /// <summary>Gap between cells. Default 0.</summary>
        public SheetPoint? Spacing { get; set; }

        /// <summary>Empty margin before the first cell. Default 0.</summary>
        public SheetPoint? Offset { get; set; }

        /// <summary>Cell size; give both, or give Size instead.</summary>
        public int? CellWidth { get; set; }

        public int? CellHeight { get; set; }

        /// <summary>Size of the sheet image; the cell size is derived from it when CellWidth/CellHeight are not given.</summary>
        public SheetSize? Size { get; set; }

        /// <summary>Sheet image file name; null leaves it unnamed.</summary>
        public string Image { get; set; }

        /// <summary>Frame names are this prefix plus a zero-padded index. Default "frame_".</summary>
        public string FramePrefix { get; set; } = "frame_";

        /// <summary>Name of the animation holding every frame. Default "default".</summary>
        public string AnimationName { get; set; } = "default";

        /// <summary>Frame rate in frames per second. Default 10.</summary>
        public double FrameRate { get; set; } = 10;

        /// <summary>Whether the animation repeats. Default true.</summary>
        public bool Loop { get; set; } = true;

        public SheetPoint? Pivot { get; set; }
    }

    /// <summary>Cuts a uniform grid into frames, named prefix + zero-padded index, wrapped in one animation.</summary>
    public static class GridParser
    {
        public static SpriteSheet Parse(GridOptions options, SheetErrorCode code = SheetErrorCode.InvalidOption)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            Context ctx = new Context(code);
            int columns = Check.Int(options.Columns, ctx.At("Columns"), 1);
            int rows = Check.Int(options.Rows, ctx.At("Rows"), 1);
            long cells = (long)columns * rows;
            int frameCount;
            if (options.FrameCount.HasValue) frameCount = Check.Int(options.FrameCount.Value, ctx.At("FrameCount"), 1);
            else if (cells > int.MaxValue) throw ctx.Fail("the " + columns + "×" + rows + " grid has too many cells to name");
            else frameCount = (int)cells;
            if (frameCount > cells) throw ctx.Fail("FrameCount (" + frameCount + ") exceeds the " + columns + "×" + rows + " grid (" + cells + " cells).");
            SheetPoint spacing = Check.WholePair(options.Spacing, ctx.At("Spacing"));
            SheetPoint offset = Check.WholePair(options.Offset, ctx.At("Offset"));
            bool hasCell = options.CellWidth.HasValue || options.CellHeight.HasValue;
            if (hasCell && !(options.CellWidth.HasValue && options.CellHeight.HasValue))
                throw ctx.Fail("CellWidth and CellHeight must be given together.");
            SheetSize? size = options.Size;
            if (size.HasValue)
            {
                Check.Int32(JsonValue.FromNumber(size.Value.W), ctx.At("Size.W"), 1);
                Check.Int32(JsonValue.FromNumber(size.Value.H), ctx.At("Size.H"), 1);
            }
            int cellW, cellH;
            if (hasCell)
            {
                cellW = Check.Int(options.CellWidth.Value, ctx.At("CellWidth"), 1);
                cellH = Check.Int(options.CellHeight.Value, ctx.At("CellHeight"), 1);
            }
            else if (size.HasValue)
            {
                // Derived cells take the remaining pixels; a leftover strip smaller than a column stays unused.
                cellW = (int)Math.Floor((size.Value.W - 2 * offset.X - (columns - 1) * spacing.X) / columns);
                cellH = (int)Math.Floor((size.Value.H - 2 * offset.Y - (rows - 1) * spacing.Y) / rows);
            }
            else
            {
                throw ctx.Fail("give either the cell size (CellWidth and CellHeight) or the sheet size (Size).");
            }
            double extentW = 2 * offset.X + columns * (double)cellW + (columns - 1) * spacing.X;
            double extentH = 2 * offset.Y + rows * (double)cellH + (rows - 1) * spacing.Y;
            if (cellW < 1 || cellH < 1)
                throw ctx.Fail("no room for " + columns + "×" + rows + " cells of at least 1px inside " + size.Value + " with this offset and spacing.");
            if (size.HasValue && (extentW > size.Value.W || extentH > size.Value.H))
                throw ctx.Fail("the " + columns + "×" + rows + " grid of " + cellW + "×" + cellH + " cells (" + extentW + "×" + extentH + ") does not fit inside the " + size.Value + " sheet.");
            string prefix = options.FramePrefix ?? "frame_";
            Check.Text(prefix, ctx.At("FramePrefix"), true);
            int pad = Math.Max(2, (frameCount - 1).ToString(CultureInfo.InvariantCulture).Length);
            SheetPoint? pivot = options.Pivot;
            if (pivot.HasValue) Check.Point(pivot.Value, ctx.At("Pivot"));
            double frameRate = Check.Positive(options.FrameRate, ctx.At("FrameRate"));
            string animationName = Check.Text(options.AnimationName, ctx.At("AnimationName"));
            string image = options.Image == null ? null : Check.Text(options.Image, ctx.At("Image"));
            string zeros = new string('0', pad);
            var frames = new List<SheetFrame>(frameCount);
            for (int i = 0; i < frameCount; i++)
            {
                int col = i % columns, row = i / columns;
                var rect = new SheetRect(offset.X + col * (cellW + spacing.X), offset.Y + row * (cellH + spacing.Y), cellW, cellH);
                frames.Add(new SheetFrame(prefix + i.ToString(zeros, CultureInfo.InvariantCulture), rect, false, false, new SheetRect(0, 0, cellW, cellH), new SheetSize(cellW, cellH), pivot, null));
            }
            List<string> names = frames.ConvertAll(f => f.Name);
            SheetMeta meta = new SheetMeta(image, size ?? new SheetSize(extentW, extentH), null, null, null, null);
            return new SpriteSheet(meta, frames, new List<SheetAnimation> { new SheetAnimation(animationName, names, frameRate, options.Loop) });
        }
    }
}
