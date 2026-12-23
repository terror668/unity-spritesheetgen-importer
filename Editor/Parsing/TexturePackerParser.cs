using System;
using System.Collections.Generic;
using System.Linq;

namespace SpriteSheetGen.Importer.Parsing
{
    /// <summary>Options every parser accepts; null means "as the source says".</summary>
    public sealed class ParseOptions
    {
        public double? FrameRate { get; set; }

        public bool? Loop { get; set; }

        /// <summary>Sheet image file name, overriding the source.</summary>
        public string Image { get; set; }

        /// <summary>Pivot (0..1, origin top-left) for frames whose source has none.</summary>
        public SheetPoint? Pivot { get; set; }

        /// <summary>Name of the animation holding every frame when the source lists no animations. Default "default".</summary>
        public string DefaultAnimationName { get; set; }

        /// <summary>Order frames by name (digit runs compared as numbers) before building the default animation.</summary>
        public bool SortFrames { get; set; }

        internal void Validate()
        {
            if (Image == "") throw Check.Option.At("Image").Fail("must be a non-empty string");
            if (DefaultAnimationName == "") throw Check.Option.At("DefaultAnimationName").Fail("must be a non-empty string");
            if (FrameRate.HasValue) Check.Positive(FrameRate.Value, Check.Option.At("FrameRate"));
            if (Pivot.HasValue) Check.Point(Pivot.Value, Check.Option.At("Pivot"));
        }
    }

    /// <summary>
    /// Reads TexturePacker JSON (hash or array), Aseprite JSON (hash plus meta.frameTags)
    /// and single-image Phaser multi-atlas JSON.
    /// </summary>
    public static class TexturePackerParser
    {
        /// <summary>Frame rate of sources that carry no timing.</summary>
        public const double DefaultFrameRate = 10;

        public static SpriteSheet Parse(string json, ParseOptions options = null)
        {
            return Parse(Check.Object(JsonParser.Parse(json), Check.Json), options);
        }

        public static SpriteSheet Parse(JsonValue root, ParseOptions options = null)
        {
            JsonValue json = Check.Object(root, Check.Json);
            ParseOptions opts = options ?? new ParseOptions();
            opts.Validate();
            List<SheetFrame> frames = ReadFrames(json);
            // A pivot given as an option applies to frames whose source has none.
            if (opts.Pivot.HasValue)
                for (int i = 0; i < frames.Count; i++)
                    if (!frames[i].Pivot.HasValue) frames[i] = frames[i].WithPivot(opts.Pivot.Value);
            JsonValue textures = json["textures"];
            JsonValue first = textures.IsArray && textures.Length > 0 ? textures[0] : JsonValue.Null;
            Meta meta = ReadMeta(json, opts.Image, first.IsObject ? first : JsonValue.Null);
            if (meta.Info.Size.HasValue) CheckInside(frames, meta.Info.Size.Value, meta.Info.Image);
            Dictionary<string, SheetFrame> index = IndexFrames(frames);
            bool loop = opts.Loop ?? meta.Loop ?? true;
            var animations = new List<SheetAnimation>();
            foreach (NamedList list in ReadLists(json, frames, opts.DefaultAnimationName, opts.SortFrames))
            {
                var members = new List<SheetFrame>(list.Names.Count);
                foreach (string frameName in list.Names)
                {
                    SheetFrame frame;
                    if (!index.TryGetValue(frameName, out frame)) throw Check.Sheet.Fail("Animation \"" + list.Name + "\" references unknown frame \"" + frameName + "\".");
                    members.Add(frame);
                }
                double rate = opts.FrameRate ?? meta.FrameRate ?? RateFrom(members) ?? DefaultFrameRate;
                animations.Add(new SheetAnimation(list.Name, list.Names, rate, loop));
            }
            return new SpriteSheet(meta.Info, frames, animations);
        }

        sealed class Meta
        {
            public SheetMeta Info;
            public double? FrameRate;
            public bool? Loop;
        }

        static Meta ReadMeta(JsonValue json, string optionImage, JsonValue texture)
        {
            JsonValue raw = json["meta"].IsObject ? json["meta"] : JsonValue.EmptyObject;
            Context ctx = Check.Sheet.At("meta");
            string image = optionImage;
            if (image == null && texture.IsObject) image = Check.Text(texture["image"], Check.Sheet.At("textures[0].image"));
            if (image == null)
            {
                if (!raw.Has("image")) throw new SheetException(SheetErrorCode.InvalidSheet, null, "The sheet does not name its image (meta.image is missing); set ParseOptions.Image.");
                image = Check.Text(raw["image"], ctx.At("image"));
            }
            string Str(string key)
            {
                JsonValue v = raw[key];
                return v.IsString ? v.Text : null;
            }
            return new Meta
            {
                Info = new SheetMeta(image, raw.Has("size") ? (SheetSize?)Check.Size(raw["size"], ctx.At("size")) : null, Str("app"), Str("version"), Str("format"), Str("scale")),
                FrameRate = raw.Has("frameRate") ? (double?)Check.Positive(raw["frameRate"], ctx.At("frameRate")) : null,
                Loop = raw["loop"].IsBool ? (bool?)raw["loop"].Bool : null
            };
        }

        static void CheckInside(List<SheetFrame> frames, SheetSize size, string image)
        {
            foreach (SheetFrame frame in frames)
                if (frame.Frame.X + frame.Frame.W > size.W || frame.Frame.Y + frame.Frame.H > size.H)
                    throw Check.Sheet.Fail("Frame \"" + frame.Name + "\" extends outside the " + JsonValue.NumberText(size.W) + "×" + JsonValue.NumberText(size.H) + " sheet \"" + image + "\".");
        }

        static List<SheetFrame> ReadFrames(JsonValue json)
        {
            JsonValue raw;
            string label;
            bool present;
            if (json.Has("textures") && json["textures"].IsArray)
            {
                JsonValue textures = json["textures"];
                // Phaser's multi-atlas JSON wraps TexturePacker's array format in a textures array.
                if (textures.Length != 1)
                    throw Check.Sheet.Fail("Only single-image atlases are supported; \"textures\" has " + textures.Length + " entries.");
                JsonValue texture = Check.Object(textures[0], Check.Sheet.At("textures[0]"));
                raw = texture["frames"];
                label = "textures[0].frames";
                present = texture.Has("frames");
            }
            else
            {
                raw = json["frames"];
                label = "frames";
                present = json.Has("frames");
            }
            var names = new List<string>();
            var datas = new List<JsonValue>();
            if (raw.IsObject)
            {
                foreach (string key in raw.Keys)
                {
                    names.Add(key);
                    datas.Add(raw[key]);
                }
            }
            else if (raw.IsArray)
            {
                for (int i = 0; i < raw.Length; i++)
                {
                    JsonValue data = raw[i];
                    names.Add(data.IsObject && data["filename"].IsString ? data["filename"].Text : null);
                    datas.Add(data);
                }
            }
            else if (!present)
            {
                throw Check.Sheet.Fail("Missing \"" + label + "\".");
            }
            else
            {
                throw Check.Sheet.Fail("\"" + label + "\" must be an object (JSON hash) or an array (JSON array) of frames, got " + Check.Describe(raw));
            }
            if (names.Count == 0) throw Check.Sheet.Fail("\"" + label + "\" is empty.");
            var frames = new List<SheetFrame>(names.Count);
            for (int i = 0; i < names.Count; i++) frames.Add(ReadFrame(names[i], datas[i]));
            return frames;
        }

        static bool HasValue(JsonValue obj, string key) => obj.TryGet(key, out JsonValue v) && !v.IsNull;

        static SheetFrame ReadFrame(string name, JsonValue data)
        {
            if (string.IsNullOrEmpty(name)) throw Check.Sheet.At("frame name").Fail("must be a non-empty string, got " + (name == null ? "null" : "\"\""));
            Context ctx = Check.Sheet.At("frame \"" + name + "\"");
            JsonValue src = Check.Object(data, ctx);
            // TexturePacker describes a rotated frame upright: frame.w and frame.h are the sprite's own size.
            SheetRect upright = Check.Rect(src["frame"], ctx.At("frame"));
            bool rotated = src["rotated"].IsBool && src["rotated"].Bool;
            bool trimmed = src["trimmed"].IsBool && src["trimmed"].Bool;
            // Packed rotated, the frame lies on its side in the sheet, where it takes up height × width.
            SheetRect frame = rotated ? new SheetRect(upright.X, upright.Y, upright.H, upright.W) : upright;
            SheetSize sourceSize;
            SheetRect spriteSourceSize;
            // Only a trimmed frame says where it sits in its untrimmed image.
            if (trimmed)
            {
                sourceSize = Check.Size(src["sourceSize"], ctx.At("sourceSize"));
                spriteSourceSize = Check.Rect(src["spriteSourceSize"], ctx.At("spriteSourceSize"));
                double w = upright.W;
                double h = upright.H;
                if (spriteSourceSize.W != w || spriteSourceSize.H != h)
                    throw ctx.Fail("spriteSourceSize (" + spriteSourceSize.W + "×" + spriteSourceSize.H + ") must match the frame (" + w + "×" + h + (rotated ? ", as TexturePacker writes a rotated frame: upright" : "") + ")");
                if (spriteSourceSize.X + w > sourceSize.W || spriteSourceSize.Y + h > sourceSize.H)
                    throw ctx.Fail("the trimmed frame (" + w + "×" + h + " at " + spriteSourceSize.X + "," + spriteSourceSize.Y + ") does not fit inside sourceSize (" + sourceSize.W + "×" + sourceSize.H + ")");
            }
            else
            {
                sourceSize = new SheetSize(upright.W, upright.H);
                spriteSourceSize = new SheetRect(0, 0, upright.W, upright.H);
            }
            bool hasPivot = HasValue(src, "pivot");
            JsonValue rawPivot = hasPivot ? src["pivot"] : HasValue(src, "anchor") ? src["anchor"] : JsonValue.Null;
            JsonValue rawDuration = src["duration"];
            return new SheetFrame(
                name,
                frame,
                rotated,
                trimmed,
                spriteSourceSize,
                sourceSize,
                rawPivot.IsNull ? null : (SheetPoint?)Check.Point(rawPivot, ctx.At(hasPivot ? "pivot" : "anchor")),
                HasValue(src, "duration") ? Check.Positive(rawDuration, ctx.At("duration")) : null);
        }

        static Dictionary<string, SheetFrame> IndexFrames(List<SheetFrame> frames)
        {
            var index = new Dictionary<string, SheetFrame>();
            foreach (SheetFrame frame in frames)
            {
                if (index.ContainsKey(frame.Name)) throw Check.Sheet.Fail("Duplicate frame name \"" + frame.Name + "\".");
                index[frame.Name] = frame;
            }
            return index;
        }

        sealed class NamedList
        {
            public string Name;
            public List<string> Names;
        }

        static List<NamedList> ReadLists(JsonValue json, List<SheetFrame> frames, string defaultName, bool sort)
        {
            var lists = new List<NamedList>();
            if (json.Has("animations"))
            {
                Context ctx = Check.Sheet.At("animations");
                JsonValue animations = Check.Object(json["animations"], ctx);
                foreach (string name in animations.Keys)
                {
                    Context listCtx = ctx.At(name);
                    var names = new List<string>();
                    foreach (JsonValue frame in Check.Array(animations[name], listCtx).Items) names.Add(Check.Text(frame, listCtx));
                    if (names.Count == 0) throw listCtx.Fail("must list at least one frame");
                    lists.Add(new NamedList { Name = Check.Text(JsonValue.FromString(name), ctx.At("name")), Names = names });
                }
                return lists;
            }
            JsonValue meta = json["meta"].IsObject ? json["meta"] : JsonValue.EmptyObject;
            if (meta.Has("frameTags"))
            {
                // Aseprite: tags index into the frame order.
                Context ctx = Check.Sheet.At("meta.frameTags");
                foreach (JsonValue item in Check.Array(meta["frameTags"], ctx).Items)
                {
                    JsonValue tag = Check.Object(item, Check.Sheet.At("meta.frameTags[]"));
                    string name = Check.Text(tag["name"], Check.Sheet.At("meta.frameTags[].name"));
                    Context tagCtx = Check.Sheet.At("meta.frameTags \"" + name + "\"");
                    int from = Check.Int32(tag["from"], tagCtx.At("from"), 0);
                    int to = Check.Int32(tag["to"], tagCtx.At("to"), 0);
                    if (to < from || to >= frames.Count) throw tagCtx.Fail("must cover existing frames (from " + from + " to " + to + " of " + frames.Count + ")");
                    JsonValue directionValue = tag["direction"];
                    string direction = directionValue.IsString ? directionValue.Text : directionValue.IsNull ? "forward" : null;
                    if (direction != "forward" && direction != "reverse" && direction != "pingpong")
                        throw tagCtx.At("direction").Fail("must be \"forward\", \"reverse\" or \"pingpong\", got " + Check.Describe(directionValue));
                    var names = new List<string>();
                    for (int i = from; i <= to; i++) names.Add(frames[i].Name);
                    if (direction == "reverse") names.Reverse();
                    else if (direction == "pingpong")
                        for (int i = names.Count - 2; i >= 1; i--) names.Add(names[i]);
                    lists.Add(new NamedList { Name = name, Names = names });
                }
                return lists;
            }
            IEnumerable<SheetFrame> ordered = frames;
            if (sort) ordered = ordered.OrderBy(f => f.Name, Comparer<string>.Create(FrameNameOrder.Compare));
            lists.Add(new NamedList { Name = defaultName ?? "default", Names = ordered.Select(f => f.Name).ToList() });
            return lists;
        }

        /// <summary>Frame rate implied by per-frame durations, in ms.</summary>
        static double? RateFrom(List<SheetFrame> frames)
        {
            double total = 0;
            int timed = 0;
            foreach (SheetFrame frame in frames)
                if (frame.Duration.HasValue) { total += frame.Duration.Value; timed++; }
            return timed == 0 ? (double?)null : (1000 * timed) / total;
        }
    }
}
