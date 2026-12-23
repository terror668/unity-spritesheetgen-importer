# SpriteSheetGen Importer for Unity

Slices Unity 2D sprite sheets from their JSON. Point it at a texture and every frame of the sheet becomes a named sub-sprite with the right rectangle and pivot, without opening the Sprite Editor. It reads the PNG + JSON exports of [SpriteSheetGen](https://spritesheetgen.com/) (see its [Unity and Phaser import guide](https://spritesheetgen.com/guides/unity-phaser-sprite-sheet-import/)), and just as well any TexturePacker or Aseprite atlas.

- Reads **TexturePacker JSON** (hash and array), **Aseprite JSON** (hash with `frameTags`), single-image **Phaser multi-atlas JSON**, a **SpriteSheetGen `export.json`**, or a **uniform grid** you describe in code.
- Writes through Unity's `ISpriteEditorDataProvider`: Sprite Mode **Multiple**, one `SpriteRect` per frame, pivots converted, sprite IDs of same-named sprites kept so scene references survive a re-slice.
- **Automatic**: a texture whose sheet JSON sits next to it is sliced on import, and re-sliced whenever it is re-imported.
- No third-party dependencies, no network requests, no absolute paths. Unity 2021.3+.

## Install

Package Manager → **+** → *Add package from git URL*:

```
https://github.com/terror668/unity-spritesheetgen-importer.git#v1.0.1
```

or in `Packages/manifest.json`:

```json
  "com.terror668.spritesheetgen-importer": "https://github.com/terror668/unity-spritesheetgen-importer.git#v1.0.1"
```

`com.unity.2d.sprite` (the Sprite Editor module) is pulled in automatically.

## Use

### Automatic import

Put the PNG and its JSON in the same folder. On import the texture is switched to Sprite Mode *Multiple* and sliced from the first of these that describes it:

| JSON next to the texture | Used when |
| --- | --- |
| `<texture name>.json` (`hero.png` + `hero.json`) | it is a TexturePacker / Aseprite / multi-atlas sheet whose `meta.image` (if any) is the texture, and whose declared size matches the PNG |
| `export.json` | its `width` × `height` match the PNG (SpriteSheetGen writes it next to `sheet.png`) |

Any other JSON is left alone. The slices live in the texture's `.meta` file, so commit it.

### Menu

- Select a texture **and** a JSON file → **Assets ▸ SpriteSheetGen ▸ Apply JSON to Texture**.
- Select one or more textures → **Assets ▸ SpriteSheetGen ▸ Slice from JSON next to texture**.

### Code

```csharp
using SpriteSheetGen.Importer;
using SpriteSheetGen.Importer.Parsing;

var sheet = SpriteSheetParser.Parse(jsonText);                       // detects the format
SpriteSheetGenImporter.Apply(texture, sheet, new ImportOptions { PixelPerfect = true, DefaultPivot = new Vector2(0.5f, 1f) });

// A plain grid PNG without JSON: say how it is laid out
SpriteSheetGenImporter.ApplyGrid(texture, new GridOptions { Columns = 8, Rows = 2, CellWidth = 16, CellHeight = 20, FrameCount = 15 });
```

`Apply` returns the number of sprites written and the frames it had to skip; `LoadSheet("Assets/hero.json")` parses a JSON asset. The parsers are plain C# without Unity types, so `SpriteSheetParser`, `TexturePackerParser`, `ExportManifestParser` and `GridParser` run anywhere.

## What maps to what

| Source | Sprite names | Pivot |
| --- | --- | --- |
| TexturePacker hash / array | the key or `filename`, extension removed | `pivot` or `anchor` |
| Aseprite JSON | the hash key | none |
| SpriteSheetGen `export.json` | `<animationName>_00…` | `ImportOptions.DefaultPivot` |
| `GridOptions` | `<FramePrefix>00…` | `GridOptions.Pivot` or `ImportOptions.DefaultPivot` |

Frames without a pivot get Unity's centre. `SpriteSheet.Animations` lists each animation's frame names, frame rate and loop flag (TexturePacker `animations`, Aseprite `frameTags`, `export.json`'s `fps` and `settings.ends`) for building AnimationClips.

## Rules worth knowing

- **Coordinates.** JSON measures `y` from the top; Unity's `SpriteRect.rect` from the bottom, so `y` becomes `textureHeight − y − h`. The height is the *source* PNG's, read from its header, so a `Max Size` smaller than the sheet does not skew the slices (a warning tells you when it downscales them).
- **Pivot.** A frame's `pivot` (or `anchor`) is normalised inside its frame rectangle with the origin top-left; Unity gets `(x, 1 − y)`.
- **Rotated frames.** TexturePacker writes a `rotated: true` frame upright: its `frame.w`/`h` are the sprite's own size, and in the sheet it lies on its side, taking up `h × w`. Unity cannot store rotated sprites, so such frames are skipped and named in a warning. Turn rotation off in TexturePacker.
- **Re-slicing.** Sprite names are matched with the existing sub-sprites and their IDs kept, so references in scenes and AnimationClips survive. Sprites that are no longer in the sheet are removed.
- **Names.** The extension goes (`hero_run_0.png` → `hero_run_0`) and path separators become `_` (`enemies/slime.png` → `enemies_slime`).
- **Order.** Source order; `ImportOptions.SortFrames` sorts by name with digit runs compared as numbers (`walk_2` before `walk_10`).

Bad input throws `SheetException` with a `Code` (`InvalidJson`, `UnknownFormat`, `InvalidSheet`, `InvalidOption`) and a message that names the value: `frame "hero".frame.w: must be a number ≥ 1, got 0`.

## Tests

```sh
dotnet run --project "Tests~/SpriteSheetGen.Importer.Tests.csproj"
```

62 tests, no test-framework packages. They compile `Editor/Parsing` as a .NET Standard 2.1 library (Unity's API profile) and cover the JSON reader, both atlas parsers (including ten frames of a real TexturePacker export, five of them rotated), the grid cutter, the slicer (coordinates, pivots, names), the automatic-import matcher, the PNG header reader and the package layout. GitHub Actions runs them on Ubuntu and Windows.

CI has no Unity licence, so the editor layer (`TextureImporter`, `ISpriteEditorDataProvider`, the post-processor) is not exercised there; it follows the patterns of Unity's "Sprite Editor Data Provider API" manual page. Reports from a real project are welcome.

## License

[MIT](LICENSE)
