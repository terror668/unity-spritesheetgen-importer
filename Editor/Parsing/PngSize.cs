using System;
using System.IO;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Reads the pixel size out of a PNG header: the source size of the image, whatever Unity's Max Size does to it.</summary>
    public static class PngSize
    {
        static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        const int HeaderLength = 24; // signature, IHDR chunk length and type, width, height

        public static bool TryRead(byte[] bytes, out int width, out int height)
        {
            width = height = 0;
            if (bytes == null || bytes.Length < HeaderLength || !Matches(bytes, bytes.Length)) return false;
            width = BigEndian(bytes, 16);
            height = BigEndian(bytes, 20);
            return width > 0 && height > 0;
        }

        /// <summary>Reads the first 24 bytes of the stream and leaves it open.</summary>
        public static bool TryRead(Stream stream, out int width, out int height)
        {
            width = height = 0;
            var header = new byte[HeaderLength];
            int read = 0;
            while (read < header.Length)
            {
                int n = stream.Read(header, read, header.Length - read);
                if (n <= 0) return false;
                read += n;
            }
            if (!Matches(header, read)) return false;
            width = BigEndian(header, 16);
            height = BigEndian(header, 20);
            return width > 0 && height > 0;
        }

        static bool Matches(byte[] bytes, int length)
        {
            for (int i = 0; i < Signature.Length; i++)
                if (bytes[i] != Signature[i]) return false;
            return bytes[12] == (byte)'I' && bytes[13] == (byte)'H' && bytes[14] == (byte)'D' && bytes[15] == (byte)'R';
        }

        static int BigEndian(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];
    }
}
