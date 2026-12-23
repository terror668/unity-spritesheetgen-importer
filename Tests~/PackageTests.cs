using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpriteSheetGen.Importer.Parsing;

/// <summary>The package as Unity and people see it: manifest, assembly definition, licence, README, and nothing that should not ship.</summary>
static class PackageTests
{
    static string Root
    {
        get
        {
            for (DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "package.json"))) return dir.FullName;
            throw new Exception("package.json not found");
        }
    }

    static string Read(string relative) => File.ReadAllText(Path.Combine(Root, relative));

    static IEnumerable<string> Sources()
    {
        return Directory.EnumerateFiles(Path.Combine(Root, "Editor"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(Root, "Editor"), "*.asmdef", SearchOption.AllDirectories));
    }

    [Test]
    public static void ManifestIsValidForUpm()
    {
        JsonValue manifest = JsonParser.Parse(Read("package.json"));
        Assert.Equal("com.terror668.spritesheetgen-importer", manifest["name"].Text);
        Assert.Equal("1.0.1", manifest["version"].Text);
        Assert.Equal("2021.3", manifest["unity"].Text);
        Assert.Equal("MIT", manifest["license"].Text);
        Assert.Equal("SpriteSheetGen Importer", manifest["displayName"].Text);
        Assert.True(manifest["description"].Text.Length <= 200, "description too long for the Package Manager window");
        Assert.True(manifest["dependencies"]["com.unity.2d.sprite"].IsString, "the Sprite Editor module must be a dependency");
        Assert.Equal("https://github.com/terror668/unity-spritesheetgen-importer/issues", manifest["bugs"]["url"].Text);
    }

    [Test]
    public static void VersionIsConsistentEverywhere()
    {
        string readme = Read("README.md"), changelog = Read("CHANGELOG.md");
        Assert.Contains("## 1.0.1", changelog);
        Assert.Contains("unity-spritesheetgen-importer.git#v1.0.1", readme);
        Assert.True(Read("Editor/SpriteSheetGenImporter.cs").Contains("Version = \"1.0.1\""));
    }

    [Test]
    public static void EditorAssemblyIsEditorOnly()
    {
        JsonValue asmdef = JsonParser.Parse(Read("Editor/SpriteSheetGen.Importer.Editor.asmdef"));
        Assert.Equal("SpriteSheetGen.Importer.Editor", asmdef["name"].Text);
        Assert.Equal("Editor", string.Join(",", asmdef["includePlatforms"].Items.Select(i => i.Text)));
        Assert.Equal("Unity.2D.Sprite.Editor", string.Join(",", asmdef["references"].Items.Select(i => i.Text)));
    }

    [Test]
    public static void LicenceIsMit()
    {
        string[] lines = Read("LICENSE").Split('\n');
        Assert.Equal("MIT License", lines[0].Trim());
        Assert.Contains("Permission is hereby granted, free of charge", Read("LICENSE"));
    }

    [Test]
    public static void ReadmeLinksTheSiteOnce()
    {
        string readme = Read("README.md");
        const string guide = "https://spritesheetgen.com/guides/unity-phaser-sprite-sheet-import/";
        Assert.Equal(1, Count(readme, guide));
        Assert.True(Count(readme, "spritesheetgen.com") <= 2, "the README must stay restrained");
    }

    static int Count(string text, string part)
    {
        int n = 0;
        for (int i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal)) n++;
        return n;
    }

    [Test]
    public static void NothingReachesTheNetworkOrAMachine()
    {
        string[] forbidden = { "HttpClient", "WebClient", "UnityWebRequest", "System.Net", "http://", "https://", "/Users/", "/home/", "C:\\\\", "TODO", "FIXME" };
        foreach (string file in Sources())
        {
            string text = File.ReadAllText(file);
            foreach (string word in forbidden)
                Assert.False(text.Contains(word), Path.GetFileName(file) + " contains " + word);
        }
    }

    [Test]
    public static void PackageHoldsOnlyWhatItShould()
    {
        List<string> folders = new DirectoryInfo(Root).GetDirectories().Select(d => d.Name).Where(n => !n.StartsWith(".")).OrderBy(n => n, StringComparer.Ordinal).ToList();
        Assert.Equal("Editor,Tests~", string.Join(",", folders));
        List<string> loose = new DirectoryInfo(Root).GetFiles().Select(f => f.Name).Where(n => !n.StartsWith(".")).OrderBy(n => n, StringComparer.Ordinal).ToList();
        Assert.Equal("CHANGELOG.md,LICENSE,README.md,package.json", string.Join(",", loose));
        Assert.True(File.Exists(Path.Combine(Root, ".github", "workflows", "ci.yml")), "CI workflow missing");
    }
}
