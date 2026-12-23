using System;
using System.Collections.Generic;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Axis-aligned rectangle in sheet pixels.</summary>
    public struct SheetRect : IEquatable<SheetRect>
    {
        public readonly double X, Y, W, H;

        public SheetRect(double x, double y, double w, double h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public bool Equals(SheetRect other) => X == other.X && Y == other.Y && W == other.W && H == other.H;

        public override bool Equals(object obj) => obj is SheetRect && Equals((SheetRect)obj);

        public override int GetHashCode() => unchecked((((X.GetHashCode() * 397) ^ Y.GetHashCode()) * 397 ^ W.GetHashCode()) * 397 ^ H.GetHashCode());

        public override string ToString() => X + "," + Y + " " + W + "x" + H;
    }

    /// <summary>Size in pixels.</summary>
    public struct SheetSize : IEquatable<SheetSize>
    {
        public readonly double W, H;

        public SheetSize(double w, double h)
        {
            W = w;
            H = h;
        }

        public bool Equals(SheetSize other) => W == other.W && H == other.H;

        public override bool Equals(object obj) => obj is SheetSize && Equals((SheetSize)obj);

        public override int GetHashCode() => unchecked(W.GetHashCode() * 397 ^ H.GetHashCode());

        public override string ToString() => W + "×" + H;
    }

    /// <summary>A point; pivots are normalised to 0..1 inside a frame, from its top-left corner.</summary>
    public struct SheetPoint : IEquatable<SheetPoint>
    {
        public readonly double X, Y;

        public SheetPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(SheetPoint other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is SheetPoint && Equals((SheetPoint)obj);

        public override int GetHashCode() => unchecked(X.GetHashCode() * 397 ^ Y.GetHashCode());

        public override string ToString() => X + "," + Y;
    }

    /// <summary>One frame of a sheet: a rectangle in the sheet image plus the data TexturePacker writes next to it.</summary>
    public sealed class SheetFrame
    {
        public SheetFrame(string name, SheetRect frame, bool rotated, bool trimmed, SheetRect spriteSourceSize, SheetSize sourceSize, SheetPoint? pivot, double? duration)
        {
            Name = name;
            Frame = frame;
            Rotated = rotated;
            Trimmed = trimmed;
            SpriteSourceSize = spriteSourceSize;
            SourceSize = sourceSize;
            Pivot = pivot;
            Duration = duration;
        }

        /// <summary>Frame name, unique in its sheet (TexturePacker's "filename").</summary>
        public string Name { get; }

        /// <summary>Where the frame sits in the sheet image, origin top-left. For rotated frames this is the rectangle after rotation, h × w.</summary>
        public SheetRect Frame { get; }

        /// <summary>The source image was rotated 90° clockwise when packed.</summary>
        public bool Rotated { get; }

        /// <summary>Transparent pixels were cut off before packing; SpriteSourceSize says where the rest belongs.</summary>
        public bool Trimmed { get; }

        /// <summary>Where the (trimmed) frame sits inside the untrimmed source image.</summary>
        public SheetRect SpriteSourceSize { get; }

        /// <summary>Size of the untrimmed source image.</summary>
        public SheetSize SourceSize { get; }

        /// <summary>Pivot inside the frame, normalised 0..1 from its top-left corner. Null when the source has none.</summary>
        public SheetPoint? Pivot { get; }

        /// <summary>How long the frame is shown, in milliseconds. Null when the source has no per-frame timing.</summary>
        public double? Duration { get; }

        public SheetFrame WithPivot(SheetPoint pivot) => new SheetFrame(Name, Frame, Rotated, Trimmed, SpriteSourceSize, SourceSize, pivot, Duration);
    }

    /// <summary>A named sequence of frames.</summary>
    public sealed class SheetAnimation
    {
        public SheetAnimation(string name, List<string> frames, double frameRate, bool loop)
        {
            Name = name;
            Frames = frames;
            FrameRate = frameRate;
            Loop = loop;
        }

        public string Name { get; }

        /// <summary>Frame names in playback order.</summary>
        public IReadOnlyList<string> Frames { get; }

        /// <summary>Playback speed in frames per second.</summary>
        public double FrameRate { get; }

        public bool Loop { get; }
    }

    /// <summary>What the source says about the sheet image.</summary>
    public sealed class SheetMeta
    {
        public SheetMeta(string image, SheetSize? size, string app, string version, string format, string scale)
        {
            Image = image;
            Size = size;
            App = app;
            Version = version;
            Format = format;
            Scale = scale;
        }

        /// <summary>File name of the sheet image, e.g. "hero.png"; null when the source does not name it.</summary>
        public string Image { get; }

        /// <summary>Size of the sheet image, when the source declares it.</summary>
        public SheetSize? Size { get; }

        public string App { get; }

        public string Version { get; }

        public string Format { get; }

        public string Scale { get; }
    }

    /// <summary>The parsed sheet.</summary>
    public sealed class SpriteSheet
    {
        public SpriteSheet(SheetMeta meta, List<SheetFrame> frames, List<SheetAnimation> animations)
        {
            Meta = meta;
            Frames = frames;
            Animations = animations;
        }

        public SheetMeta Meta { get; }

        /// <summary>Every frame, in source order.</summary>
        public IReadOnlyList<SheetFrame> Frames { get; }

        /// <summary>Every animation, in source order. Sources without animation data get one animation holding all frames.</summary>
        public IReadOnlyList<SheetAnimation> Animations { get; }
    }
}
