using System;
using SpriteSheetGen.Importer.Parsing;

static class JsonParserTests
{
    [Test]
    public static void ReadsNestedValuesInKeyOrder()
    {
        JsonValue root = JsonParser.Parse(@"{""b"": 1, ""a"": {""c"": [true, false, null]}, ""s"": ""x\""y\u0041\n"", ""neg"": -1.5e2}");
        Assert.Equal("b,a,s,neg", string.Join(",", root.Keys));
        Assert.Equal(JsonKind.Bool, root["a"]["c"][0].Kind);
        Assert.True(root["a"]["c"][1].Bool == false);
        Assert.True(root["a"]["c"][2].IsNull);
        Assert.Equal("x\"yA\n", root["s"].Text);
        Assert.Equal(-150.0, root["neg"].Number);
        Assert.Equal(4, root.Length);
    }

    [Test]
    public static void LastDuplicateKeyWins()
    {
        JsonValue root = JsonParser.Parse(@"{""a"": 1, ""a"": 2}");
        Assert.Equal(2.0, root["a"].Number);
        Assert.Equal(1, root.Length);
    }

    [Test]
    public static void DecodesEscapesAndSurrogatePairs()
    {
        Assert.Equal("😀 / \\\n\t", JsonParser.Parse(@"[""\uD83D\uDE00 \/ \\\n\t""]")[0].Text);
    }

    [Test]
    public static void RejectsTrailingComma()
    {
        SheetException e = Assert.Throws<SheetException>(() => JsonParser.Parse("[1,]"));
        Assert.Equal(SheetErrorCode.InvalidJson, e.Code);
    }

    [Test]
    public static void RejectsComments()
    {
        Assert.Throws<SheetException>(() => JsonParser.Parse("{ /* note */ }"));
    }

    [Test]
    public static void RejectsTrailingContent()
    {
        Assert.Throws<SheetException>(() => JsonParser.Parse("{} x"));
    }

    [Test]
    public static void RejectsSingleQuotes()
    {
        Assert.Throws<SheetException>(() => JsonParser.Parse("{'a': 1}"));
    }

    [Test]
    public static void RejectsLeadingZeros()
    {
        Assert.Throws<SheetException>(() => JsonParser.Parse("[01]"));
    }

    [Test]
    public static void ReportsLineAndColumn()
    {
        SheetException e = Assert.Throws<SheetException>(() => JsonParser.Parse("{\n  \"a\": ,\n}"));
        Assert.Equal(SheetErrorCode.InvalidJson, e.Code);
        Assert.Contains("line 2, column 8", e.Message);
    }

    [Test]
    public static void SkipsByteOrderMark()
    {
        Assert.Equal(1.0, JsonParser.Parse("\uFEFF{\"a\": 1}")["a"].Number);
    }

    [Test]
    public static void RejectsRunawayNesting()
    {
        Assert.Throws<SheetException>(() => JsonParser.Parse(new string('[', 200) + new string(']', 200)));
    }

    [Test]
    public static void RootMustBeAnObjectForSheets()
    {
        SheetException e = Assert.Throws<SheetException>(() => SpriteSheetParser.Parse("[1]"));
        Assert.Equal(SheetErrorCode.InvalidJson, e.Code);
        Assert.Equal("must be an object, got an array", e.Message);
    }

    [Test]
    public static void ReadsNumbersOfEveryShape()
    {
        JsonValue n = JsonParser.Parse("[0, -0.5, 1e3, 1234567890123, 1E-2]");
        Assert.Equal(0.0, n[0].Number);
        Assert.Equal(-0.5, n[1].Number);
        Assert.Equal(1000.0, n[2].Number);
        Assert.Equal(1234567890123.0, n[3].Number);
        Assert.Equal(0.01, n[4].Number);
    }

    [Test]
    public static void MissingMemberIsNullAndAbsent()
    {
        JsonValue root = JsonParser.Parse(@"{""n"": null}");
        Assert.True(root["n"].IsNull);
        Assert.True(root["n"].Has("nothing") == false && root["nothing"].IsNull);
        Assert.True(root.TryGet("n", out JsonValue n) && n.IsNull);
        Assert.False(root.TryGet("x", out _));
        Assert.Equal("null", JsonValue.Describe(JsonValue.Null));
        Assert.Equal("an array", JsonValue.Describe(JsonParser.Parse("[]")));
        Assert.Equal("\"walk\"", JsonValue.Describe(JsonValue.FromString("walk")));
        Assert.Equal("0", JsonValue.NumberText(0.0));
    }
}
