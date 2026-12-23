# Changelog

All notable changes to this package are documented here. The format follows Keep a Changelog and the versioning follows SemVer.

## 1.0.0 — 2026-12-23

### Added
- Reads TexturePacker JSON (hash and array), Aseprite JSON (`meta.frameTags`), single-image Phaser multi-atlas JSON, SpriteSheetGen `export.json` and uniform grids (`GridOptions`).
- Applies a sheet to a texture through `ISpriteEditorDataProvider`: Sprite Mode Multiple, one `SpriteRect` per frame, pivots converted, sprite IDs of same-named sprites kept.
- Automatic slicing on import when the sheet JSON sits next to the texture (`hero.png` + `hero.json`, or `export.json`).
- Menu commands under Assets ▸ SpriteSheetGen, and a public API (`SpriteSheetGenImporter.Apply`, `ApplyJson`, `ApplyGrid`, `LoadSheet`).
- Console test suite (no test-framework packages) and CI on Ubuntu and Windows.
