using System;
using System.IO;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Decides whether a parsed sheet is the description of a given image file.</summary>
    public static class SheetBinder
    {
        /// <summary>
        /// True when the sheet names imageFileName (when it names an image at all) and declares the image's size
        /// (when it declares one). What automatic import requires; anything else is left alone.
        /// </summary>
        public static bool Binds(SpriteSheet sheet, string imageFileName, double width, double height)
        {
            if (sheet.Meta.Image != null && !SameFileName(sheet.Meta.Image, imageFileName)) return false;
            return !sheet.Meta.Size.HasValue || Fits(sheet, width, height);
        }

        /// <summary>Throws InvalidSheet when the sheet declares a size other than the image's.</summary>
        public static void CheckSize(SpriteSheet sheet, double width, double height)
        {
            if (!Fits(sheet, width, height))
                throw Check.Sheet.At("meta.size").Fail("the sheet describes a " + JsonValue.NumberText(sheet.Meta.Size.Value.W) + "×" + JsonValue.NumberText(sheet.Meta.Size.Value.H) + " image, but the texture is " + JsonValue.NumberText(width) + "×" + JsonValue.NumberText(height));
        }

        static bool Fits(SpriteSheet sheet, double width, double height) => !sheet.Meta.Size.HasValue || (sheet.Meta.Size.Value.W == width && sheet.Meta.Size.Value.H == height);

        static bool SameFileName(string a, string b) => string.Equals(Path.GetFileName(a.Replace('\\', '/')), b, StringComparison.OrdinalIgnoreCase);
    }
}
