namespace SpriteSheetGen.Importer.Parsing
{
    public static class SpriteNaming
    {
        /// <summary>The Unity sprite name of a frame: "enemies/slime.png" becomes "enemies_slime".</summary>
        public static string ToSpriteName(string frameName)
        {
            string s = (frameName ?? "").Replace('\\', '/');
            int dot = s.LastIndexOf('.');
            if (dot > s.LastIndexOf('/')) s = s.Substring(0, dot);
            s = s.Replace('/', '_').Replace(':', '_');
            return s == "" ? frameName : s;
        }
    }
}
