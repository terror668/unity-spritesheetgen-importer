using System;
using System.Linq;
using SpriteSheetGen.Importer.Parsing;

static class ManifestAndGridTests
{
    [Test]
    public static void ExportManifestCutsTheGrid()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("export-walk.json"));
        Assert.Equal(8, sheet.Frames.Count);
        Assert.Equal("knight_walk_00,knight_walk_01,knight_walk_02,knight_walk_03,knight_walk_04,knight_walk_05,knight_walk_06,knight_walk_07", string.Join(",", sheet.Frames.Select(f => f.Name)));
        Assert.Equal(new SheetRect(80, 0, 16, 20), sheet.Frames[5].Frame);
        Assert.False(sheet.Frames[5].Rotated || sheet.Frames[5].Trimmed);
        Assert.Equal("knight_walk", sheet.Animations[0].Name);
        Assert.Equal(10.0, sheet.Animations[0].FrameRate);
        Assert.True(sheet.Animations[0].Loop);
        Assert.Equal(new SheetSize(128, 20), sheet.Meta.Size.Value);
        Assert.True(sheet.Meta.Image == null);
    }

    [Test]
    public static void SettingsEndsMeansPlayOnce()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("export-attack.json"));
        Assert.False(sheet.Animations[0].Loop);
        Assert.Equal(new SheetRect(16, 20, 16, 20), sheet.Frames[5].Frame);
        Assert.True(ExportManifestParser.IsExportManifest(Fixture.Json("export-attack.json")));
        Assert.True(ExportManifestParser.Parse(Fixture.Text("export-attack.json"), new ParseOptions { Loop = true }).Animations[0].Loop);
    }

    [Test]
    public static void ManifestOptionsOverrideRateAndPivot()
    {
        SpriteSheet sheet = SpriteSheetParser.Parse(Fixture.Text("export-walk.json"), new ParseOptions { FrameRate = 24, Pivot = new SheetPoint(0.5, 1) });
        Assert.Equal(24.0, sheet.Animations[0].FrameRate);
        Assert.Equal(new SheetPoint(0.5, 1), sheet.Frames[7].Pivot.Value);
    }

    [Test]
    public static void ManifestMistakesAreSheetErrors()
    {
        string json = Fixture.Text("export-attack.json").Replace("\"frameCount\": 8", "\"frameCount\": 9");
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(json));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
        Assert.Contains("FrameCount (9) exceeds the 4×2 grid (8 cells)", e.Message);
        SheetException fractional = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse(Fixture.Text("export-attack.json").Replace("\"columns\": 4", "\"columns\": 4.5")));
        Assert.Equal("columns", fractional.Path);
    }

    [Test]
    public static void GridByCells()
    {
        SpriteSheet sheet = GridParser.Parse(new GridOptions { Columns = 8, Rows = 2, CellWidth = 16, CellHeight = 20, FrameCount = 15, AnimationName = "climb", FrameRate = 12 });
        Assert.Equal(15, sheet.Frames.Count);
        Assert.Equal("frame_00,frame_01", sheet.Frames[0].Name + "," + sheet.Frames[1].Name);
        Assert.Equal("frame_14", sheet.Frames[14].Name);
        Assert.Equal(new SheetRect(16, 20, 16, 20), sheet.Frames[9].Frame);
        Assert.Equal(new SheetSize(128, 40), sheet.Meta.Size.Value);
        Assert.Equal("climb", sheet.Animations[0].Name);
        Assert.Equal(12.0, sheet.Animations[0].FrameRate);
        Assert.True(sheet.Animations[0].Loop);
        Assert.True(sheet.Meta.Image == null, "a grid without an image option does not name one");
    }

    [Test]
    public static void CellsDerivedFromTheSheetSize()
    {
        SpriteSheet sheet = GridParser.Parse(new GridOptions { Columns = 4, Size = new SheetSize(128, 32), Spacing = new SheetPoint(2, 2), Image = "tiles.png" });
        Assert.Equal(30.0, sheet.Frames[0].Frame.W);
        Assert.Equal(32.0, sheet.Frames[0].Frame.H);
        Assert.Equal(new SheetRect(96, 0, 30, 32), sheet.Frames[3].Frame);
        Assert.Equal("tiles.png", sheet.Meta.Image);
        Assert.Equal("frame_00", sheet.Frames[0].Name);
    }

    [Test]
    public static void SpacingAndOffsetPlaceTheCells()
    {
        SpriteSheet sheet = GridParser.Parse(new GridOptions { Columns = 3, CellWidth = 10, CellHeight = 10, Spacing = new SheetPoint(2, 2), Offset = new SheetPoint(4, 4), FramePrefix = "tile_", Pivot = new SheetPoint(0, 1) });
        Assert.Equal(new SheetRect(28, 4, 10, 10), sheet.Frames[2].Frame);
        Assert.Equal(new SheetSize(42, 18), sheet.Meta.Size.Value);
        Assert.Equal("tile_00", sheet.Frames[0].Name);
        Assert.Equal(new SheetPoint(0, 1), sheet.Frames[2].Pivot.Value);
    }

    [Test]
    public static void NamesWidenToTheFrameCount()
    {
        SpriteSheet sheet = GridParser.Parse(new GridOptions { Columns = 150, CellWidth = 1, CellHeight = 1 });
        Assert.Equal("frame_000", sheet.Frames[0].Name);
        Assert.Equal("frame_099", sheet.Frames[99].Name);
        Assert.Equal("frame_149", sheet.Frames[149].Name);
    }

    [Test]
    public static void BadGridsAreOptionErrorsThatNameTheValue()
    {
        SheetException TooMany() => Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 8, CellWidth = 1, CellHeight = 1, FrameCount = 9 }));
        Assert.Contains("FrameCount (9) exceeds the 8×1 grid (8 cells)", TooMany().Message);
        Assert.Equal(SheetErrorCode.InvalidOption, TooMany().Code);

        Assert.Contains("CellWidth and CellHeight must be given together", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 2, CellWidth = 8 })).Message);
        Assert.Contains("give either the cell size", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 2 })).Message);
        Assert.Contains("no room for 4×1 cells", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 4, Size = new SheetSize(3, 8) })).Message);
        Assert.Contains("does not fit inside the 20×20 sheet", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 2, CellWidth = 11, CellHeight = 5, Size = new SheetSize(20, 20) })).Message);
        Assert.Equal("Spacing.x", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 2, CellWidth = 1, CellHeight = 1, Spacing = new SheetPoint(-1, 0) })).Path);
        Assert.Equal("FrameRate", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 2, CellWidth = 1, CellHeight = 1, FrameRate = 0 })).Path);
        Assert.Equal("Columns", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 0, CellWidth = 1, CellHeight = 1 })).Path);
        Assert.Contains("too many cells", Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = int.MaxValue, Rows = int.MaxValue, CellWidth = 1, CellHeight = 1 })).Message);
    }

    [Test]
    public static void CustomCodeForCallerSuppliedGrids()
    {
        SheetException e = Assert.Throws<SheetException>(() => GridParser.Parse(new GridOptions { Columns = 0 }, SheetErrorCode.InvalidSheet));
        Assert.Equal(SheetErrorCode.InvalidSheet, e.Code);
    }
}
