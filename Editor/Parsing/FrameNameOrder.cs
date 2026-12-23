using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpriteSheetGen.Importer.Parsing
{
    public static class FrameNameOrder
    {
        /// <summary>Alphabetical order, except that runs of digits compare as numbers: walk_2 sorts before walk_10.</summary>
        public static int Compare(string a, string b)
        {
            List<string> pa = Runs(a), pb = Runs(b);
            int n = Math.Min(pa.Count, pb.Count);
            for (int i = 0; i < n; i++)
            {
                string x = pa[i], y = pb[i];
                bool dx = IsDigit(x[0]), dy = IsDigit(y[0]);
                if (dx && dy)
                {
                    double nx = double.Parse(x, CultureInfo.InvariantCulture), ny = double.Parse(y, CultureInfo.InvariantCulture);
                    if (nx != ny) return nx < ny ? -1 : 1;
                }
                else if (x != y)
                {
                    return string.CompareOrdinal(x, y) < 0 ? -1 : 1;
                }
            }
            return pa.Count - pb.Count;
        }

        static bool IsDigit(char c) => c >= '0' && c <= '9';

        static List<string> Runs(string s)
        {
            var runs = new List<string>();
            int start = 0;
            for (int i = 1; i <= s.Length; i++)
            {
                if (i == s.Length || IsDigit(s[i]) != IsDigit(s[start]))
                {
                    runs.Add(s.Substring(start, i - start));
                    start = i;
                }
            }
            return runs;
        }
    }
}
