using System;
using System.Linq;
using SpriteSheetGen.Importer.Parsing;

static class TexturePackerTests
{
    static SpriteSheet Hash() => SpriteSheetParser.Parse(Fixture.Text("texturepacker-hash.json"));

    [Test]
    public static void HashFramesKeepSourceOrderAndRects()
    {
        SpriteSheet sheet = Hash();
        Assert.Equal("hero_idle.png,hero_run_0.png,hero_run_10.png,hero_run_2.png", string.Join(",", sheet.Frames.Select(f => f.Name)));
        SheetFrame run = sheet.Frames[1];
        Assert.Equal(new SheetRect(32, 0, 28, 30), run.Frame);
        Assert.True(run.Trimmed);
        Assert.False(run.Rotated);
        Assert.Equal(new SheetRect(2, 2, 28, 30), run.SpriteSourceSize);
        Assert.Equal(new SheetSize(32, 32), run.SourceSize);
        Assert.Equal(100.0, run.Duration.Value);
        Assert.False(run.Pivot.HasValue);
        Assert.Equal(new SheetPoint(0.5, 1), sheet.Frames[0].Pivot.Value);
    }

    [Test]
    public static void RotatedFrameIsReadUprightAndLiesOnItsSideInTheSheet()
    {
        SheetFrame rotated = Hash().Frames[2];
        Assert.True(rotated.Rotated && rotated.Trimmed);
        // TexturePacker writes the frame 28×30, upright; in the sheet it is 30 wide and 28 high.
        Assert.Equal(new SheetRect(60, 0, 30, 28), rotated.Frame);
        Assert.Equal(new SheetRect(1, 2, 28, 30), rotated.SpriteSourceSize);
        Assert.Equal(new SheetSize(32, 32), rotated.SourceSize);
    }

    [Test]
    public static void RotatedFrameIsRejectedWhenSpriteSourceSizeIsNotTheUprightFrame()
    {
        // Swapping the axes of the rotated frame is not how TexturePacker writes one.
        string bad = Fixture.Text("texturepacker-hash.json").Replace(@"""spriteSourceSize"": { ""x"": 1, ""y"": 2, ""w"": 28, ""h"": 30 }", @"""spriteSourceSize"": { ""x"": 1, ""y"": 2, ""w"": 30, ""h"": 28 }");
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(bad));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Equal("frame \"hero_run_10.png\"", e.Path);
        Assert.Contains("must match the frame (28×30, as TexturePacker writes a rotated frame: upright)", e.Message);
    }

    [Test]
    public static void RealExportWithRotatedFramesParses()
    {
        // Ten frames of a real TexturePacker export, five of them packed rotated.
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("texturepacker-rotated.json"));
        Assert.Equal(10, sheet.Frames.Count);
        SheetFrame zero = sheet.Frames[0];
        Assert.Equal("0.png", zero.Name);
        Assert.Equal(new SheetRect(740, 1071, 89, 73), zero.Frame);
        Assert.Equal(new SheetRect(13, 6, 73, 89), zero.SpriteSourceSize);
        Assert.Equal(new SheetSize(100, 100), zero.SourceSize);
        SheetFrame bar = sheet.Frames[4];
        Assert.Equal("errormeterbar.png", bar.Name);
        Assert.True(bar.Rotated && !bar.Trimmed);
        Assert.Equal(new SheetRect(331, 1262, 300, 8), bar.Frame);
        Assert.Equal(new SheetSize(8, 300), bar.SourceSize);
        Assert.Equal(new SheetRect(1721, 1167, 69, 88), sheet.Frames[6].Frame);
        Assert.Equal("score", string.Join(",", sheet.Animations.Select(a => a.Name)));
        Assert.Equal("score-0.png", string.Join(",", sheet.Animations[0].Frames));
    }

    [Test]
    public static void RotatedFramesAreMeasuredAgainstTheSheetAsTheyLieInIt()
    {
        // 8×300 at y 1262 would run past the bottom of a sheet 1279 high; on its side it is 300×8 and fits.
        SpriteSheetParser.Parse(Fixture.Text("texturepacker-rotated.json"));
        string shorter = Fixture.Text("texturepacker-rotated.json").Replace(@"""size"": {""w"": 1896, ""h"": 1279}", @"""size"": {""w"": 1896, ""h"": 1269}");
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(shorter));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Contains("Frame \"errormeterbar.png\" extends outside the 1896×1269 sheet", e.Message);
        string narrower = Fixture.Text("texturepacker-rotated.json").Replace(@"""size"": {""w"": 1896, ""h"": 1279}", @"""size"": {""w"": 630, ""h"": 1279}");
        Assert.Contains("Frame \"0.png\" extends outside the 630×1279 sheet", Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(narrower)).Message);
    }

    [Test]
    public static void MetaIsReadWhole()
    {
        SheetMeta meta = Hash().Meta;
        Assert.Equal("hero.png", meta.Image);
        Assert.Equal(new SheetSize(128, 64), meta.Size.Value);
        Assert.Equal("TexturePacker", meta.App);
        Assert.Equal("7.6.0", meta.Version);
        Assert.Equal("RGBA8888", meta.Format);
        Assert.Equal("1", meta.Scale);
    }

    [Test]
    public static void AnimationsTakeRateAndLoopFromMeta()
    {
        SpriteSheet sheet = Hash();
        Assert.Equal("run,idle", string.Join(",", sheet.Animations.Select(a => a.Name)));
        Assert.Equal("hero_run_0.png,hero_run_10.png,hero_run_2.png", string.Join(",", sheet.Animations[0].Frames));
        Assert.Equal(12.0, sheet.Animations[0].FrameRate);
        Assert.False(sheet.Animations[0].Loop);
        Assert.Equal(1, sheet.Animations[1].Frames.Count);
    }

    [Test]
    public static void OptionsOverrideRateLoopAndMissingPivots()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("texturepacker-hash.json"), new ParseOptions { FrameRate = 24, Loop = true, Pivot = new SheetPoint(0.5, 1) });
        Assert.Equal(24.0, sheet.Animations[0].FrameRate);
        Assert.True(sheet.Animations[0].Loop);
        Assert.Equal(new SheetPoint(0.5, 1), sheet.Frames[1].Pivot.Value);
        Assert.Equal(new SheetPoint(0.5, 1), sheet.Frames[0].Pivot.Value);
    }

    [Test]
    public static void ArrayFormatReadsFilenamesAndAnchors()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("texturepacker-array.json"));
        Assert.Equal("hero_idle.png,hero_run_0.png,hero_run_1.png,hero_run_2.png", string.Join(",", sheet.Frames.Select(f => f.Name)));
        Assert.Equal(new SheetPoint(0.5, 1), sheet.Frames[0].Pivot.Value);
        Assert.Equal(10.0, sheet.Animations[0].FrameRate);
        Assert.True(sheet.Animations[0].Loop);
    }

    [Test]
    public static void AsepriteTagsAndDurations()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("aseprite.json"));
        Assert.Equal("walk,blink,back", string.Join(",", sheet.Animations.Select(a => a.Name)));
        Assert.Equal("0,1,2", string.Join(",", sheet.Animations[0].Frames));
        Assert.Equal("0,1,2,1", string.Join(",", sheet.Animations[1].Frames));
        Assert.Equal("3,2,1", string.Join(",", sheet.Animations[2].Frames));
        Assert.Equal(10.0, sheet.Animations[0].FrameRate);
        Assert.Equal(6.0, sheet.Animations[2].FrameRate);
        Assert.Equal("slime.png", sheet.Meta.Image);
    }

    [Test]
    public static void SingleTextureMultiAtlas()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("multiatlas.json"));
        Assert.Equal("atlas.png", sheet.Meta.Image);
        Assert.Equal("coin_0.png", sheet.Frames[0].Name);
        Assert.Equal(new SheetRect(0, 0, 16, 16), sheet.Frames[0].Frame);
    }

    [Test]
    public static void DefaultAnimationAndSorting()
    {
        string json = "{\"frames\": {\"walk_10.png\": {\"frame\": {\"x\": 0, \"y\": 0, \"w\": 1, \"h\": 1}}, \"walk_2.png\": {\"frame\": {\"x\": 1, \"y\": 0, \"w\": 1, \"h\": 1}}}, \"meta\": {\"image\": \"w.png\"}}";
        Assert.Equal("walk_10.png,walk_2.png", string.Join(",", SpriteSheetParser.Parse(json).Animations[0].Frames));
        SpriteSheet sorted = SpriteSheetParser.Parse(json, new ParseOptions { SortFrames = true });
        Assert.Equal("walk_2.png,walk_10.png", string.Join(",", sorted.Animations[0].Frames));
        Assert.Equal("default", sorted.Animations[0].Name);
    }

    [Test]
    public static void ZeroWidthIsRejectedWithItsPath()
    {
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("invalid-zero-width.json")));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Equal("frame \"a.png\".frame.w", e.Path);
        Assert.Contains("must be a number ≥ 1, got 0", e.Message);
    }

    [Test]
    public static void MissingImageNeedsAnOption()
    {
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("no-image.json")));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Contains("meta.image is missing", e.Message);
        Assert.Equal("hero.png", SpriteSheetParser.Parse(Fixture.Text("no-image.json"), new ParseOptions { Image = "hero.png" }).Meta.Image);
    }

    [Test]
    public static void DuplicateNamesAndDanglingAnimationsAreRejected()
    {
        SheetException dup = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("duplicate.json")));
        Assert.Contains("Duplicate frame name \"dup.png\"", dup.Message);
        SheetException dangling = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("dangling.json")));
        Assert.Contains("references unknown frame \"ghost.png\"", dangling.Message);
    }

    [Test]
    public static void FrameOutsideTheDeclaredSheetIsRejected()
    {
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("outside.json")));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Contains("extends outside the 128×64 sheet \"s.png\"", e.Message);
    }

    [Test]
    public static void DetectsTheFormatOrSaysWhyNot()
    {
        Assert.Equal(4, SpriteSheetParser.Parse(Fixture.Text("texturepacker-array.json")).Frames.Count);
        Assert.Equal(SheetErrorCode.UnknownFormat, Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("unknown.json"))).Code);
        Assert.Equal(SheetErrorCode.UnknownFormat, Assert.Throws<SheetException>(() => SpriteSheetParser.Parse("{\"frameWidth\": 16}")).Code);
        SheetException truncated = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("truncated.txt")));
        Assert.Equal(SheetErrorCode.InvalidJson, truncated.Code);
        SheetException empty = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("empty-frames.json")));
        Assert.Contains("\"frames\" is empty", empty.Message);
    }

    [Test]
    public static void BadOptionsAreReportedAsOptionErrors()
    {
        string json = Fixture.Text("texturepacker-hash.json");
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(json, new ParseOptions { FrameRate = 0 }));
        Assert.Equal(SheetErrorCode.InvalidOption, e.Code);
        Assert.Equal("FrameRate", e.Path);
        Assert.Equal("DefaultAnimationName", Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(json, new ParseOptions { DefaultAnimationName = "" })).Path);
        Assert.Equal("Pivot.y", Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(json, new ParseOptions { Pivot = new SheetPoint(0.5, double.NaN) })).Path);
    }
}
