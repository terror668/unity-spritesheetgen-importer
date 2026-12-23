using System;
using System.IO;
using System.Linq;
using SpriteSheetGen.Importer.Parsing;

static class SlicerTests
{
    static SpriteSheet Hash() => SpriteSheetParser.Parse(Fixture.Text("texturepacker-hash.json"));

    [Test]
    public static void FlipsYAndStripsExtensions()
    {
        SlicePlan plan = Slicer.Plan(Hash(), 128, 64);
        Assert.Equal("hero_idle,hero_run_0,hero_run_2", string.Join(",", plan.Sprites.Select(s => s.Name)));
        Assert.Equal(new SheetRect(0, 32, 32, 32), plan.Sprites[0].Rect);
        Assert.Equal(new SheetRect(32, 34, 28, 30), plan.Sprites[1].Rect);
        Assert.Equal(new SheetRect(0, 0, 32, 32), plan.Sprites[2].Rect);
        Assert.Equal("hero_run_10.png", string.Join(",", plan.Skipped));
    }

    [Test]
    public static void PivotsFlipWithTheRect()
    {
        SlicePlan plan = Slicer.Plan(Hash(), 128, 64);
        Assert.True(plan.Sprites[0].HasPivot);
        Assert.Equal(new SheetPoint(0.5, 0), plan.Sprites[0].Pivot);
        Assert.False(plan.Sprites[1].HasPivot);
    }

    [Test]
    public static void DefaultPivotFillsFramesWithoutOne()
    {
        SlicePlan plan = Slicer.Plan(Hash(), 128, 64, new SlicerOptions { DefaultPivot = new SheetPoint(0.5, 1) });
        Assert.Equal(new SheetPoint(0.5, 0), plan.Sprites[1].Pivot);
        Assert.Equal(new SheetPoint(0.5, 0), plan.Sprites[0].Pivot);
        Assert.Equal("DefaultPivot.x", Assert.Throws<SheetException>(() => Slicer.Plan(Hash(), 128, 64, new SlicerOptions { DefaultPivot = new SheetPoint(double.NaN, 0) })).Path);
    }

    [Test]
    public static void SortsByNaturalName()
    {
        SlicePlan plan = Slicer.Plan(Hash(), 128, 64, new SlicerOptions { SortFrames = true });
        Assert.Equal("hero_idle,hero_run_0,hero_run_2", string.Join(",", plan.Sprites.Select(s => s.Name)));
        Assert.Equal(1, plan.Skipped.Count);
    }

    [Test]
    public static void RotatedFramesOfARealExportAreSkippedAndTheRestSliced()
    {
        SlicePlan plan = Slicer.Plan(SpriteSheetParser.Parse(Fixture.Text("texturepacker-rotated.json")), 1896, 1279);
        Assert.Equal("3,bar,followpoint,reversearrow", string.Join(",", plan.Sprites.Select(s => s.Name)));
        Assert.Equal("0.png,1.png,score-0.png,barend.png,errormeterbar.png,hpbarmid.png", string.Join(",", plan.Skipped));
        Assert.Equal(new SheetRect(1721, 24, 69, 88), plan.Sprites[0].Rect);
    }

    [Test]
    public static void FrameOutsideTheTextureIsRejected()
    {
        SheetException e = Assert.Throws<SheetException>(() => Slicer.Plan(Hash(), 50, 64));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Equal("frames[\"hero_run_0.png\"]", e.Path);
        Assert.Contains("extends outside the 50×64 texture", e.Message);
    }

    [Test]
    public static void TwoFramesCannotShareASpriteName()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse("{\"frames\": {\"a.png\": {\"frame\": {\"x\": 0, \"y\": 0, \"w\": 1, \"h\": 1}}, \"a\": {\"frame\": {\"x\": 1, \"y\": 0, \"w\": 1, \"h\": 1}}}, \"meta\": {\"image\": \"a.png\"}}");
        SheetException e = Assert.Throws<SheetException>(() => Slicer.Plan(sheet, 2, 1));
        Assert.Contains("two frames map to the sprite name \"a\"", e.Message);
    }

    [Test]
    public static void NamesFlattenPaths()
    {
        Assert.Equal("enemies_slime", SpriteNaming.ToSpriteName("enemies/slime.png"));
        Assert.Equal("walk_1", SpriteNaming.ToSpriteName("walk\\1.png"));
        Assert.Equal("a.b_c", SpriteNaming.ToSpriteName("a.b/c"));
        Assert.Equal("x", SpriteNaming.ToSpriteName("x"));
    }

    [Test]
    public static void GridsSliceRowByRow()
    {
        SlicePlan plan = Slicer.Plan(SpriteSheetParser.Parse(Fixture.Text("export-attack.json")), 64, 40);
        Assert.Equal(8, plan.Sprites.Count);
        Assert.Equal(new SheetRect(16, 0, 16, 20), plan.Sprites[5].Rect);
        Assert.Equal(new SheetRect(0, 20, 16, 20), plan.Sprites[0].Rect);
        Assert.Equal("knight_attack_05", plan.Sprites[5].Name);
        Assert.False(plan.Sprites[5].HasPivot);
    }

    [Test]
    public static void BinderChecksImageNameAndSize()
    {
        SpriteSheet hash = Hash();
        Assert.True(SheetBinder.Binds(hash, "hero.png", 128, 64));
        Assert.True(SheetBinder.Binds(hash, "HERO.PNG", 128, 64));
        Assert.False(SheetBinder.Binds(hash, "other.png", 128, 64));
        Assert.False(SheetBinder.Binds(hash, "hero.png", 64, 64));
        SpriteSheet manifest = SpriteSheetParser.Parse(Fixture.Text("export-walk.json"));
        Assert.True(SheetBinder.Binds(manifest, "sheet.png", 128, 20));
        Assert.True(SheetBinder.Binds(manifest, "anything.png", 128, 20));
        Assert.False(SheetBinder.Binds(manifest, "sheet.png", 64, 20));
    }

    [Test]
    public static void DeclaredSizeMustMatchTheTexture()
    {
        SheetException e = Assert.Throws<SheetException>(() => SheetBinder.CheckSize(Hash(), 64, 64));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Equal("meta.size", e.Path);
        Assert.Contains("describes a 128×64 image, but the texture is 64×64", e.Message);
        SheetBinder.CheckSize(Hash(), 128, 64);
    }

    static byte[] Png(int width, int height)
    {
        var bytes = new byte[24];
        new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }.CopyTo(bytes, 0);
        bytes[12] = (byte)'I'; bytes[13] = (byte)'H'; bytes[14] = (byte)'D'; bytes[15] = (byte)'R';
        bytes[16] = (byte)(width >> 24); bytes[17] = (byte)(width >> 16); bytes[18] = (byte)(width >> 8); bytes[19] = (byte)width;
        bytes[20] = (byte)(height >> 24); bytes[21] = (byte)(height >> 16); bytes[22] = (byte)(height >> 8); bytes[23] = (byte)height;
        return bytes;
    }

    [Test]
    public static void ReadsThePngHeader()
    {
        int w, h;
        Assert.True(PngSize.TryRead(Png(320, 200), out w, out h));
        Assert.Equal(320, w);
        Assert.Equal(200, h);
        Assert.False(PngSize.TryRead(Png(0, 200), out w, out h));
        Assert.False(PngSize.TryRead(new byte[] { 255, 216, 255, 224, 0, 16, 74, 70, 73, 70, 0, 1, 1, 0, 0, 1, 0, 1, 0, 0, 255, 217, 0, 0 }, out w, out h));
        Assert.False(PngSize.TryRead(new byte[8], out w, out h));
        Assert.False(PngSize.TryRead((byte[])null, out w, out h));
    }

    [Test]
    public static void ReadsThePngHeaderFromAStream()
    {
        string file = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(file, Png(4096, 4096));
            using (FileStream stream = File.OpenRead(file))
            {
                int w, h;
                Assert.True(PngSize.TryRead(stream, out w, out h));
                Assert.Equal(4096, w);
                Assert.Equal(4096, h);
            }
        }
        finally
        {
            File.Delete(file);
        }
    }
}
