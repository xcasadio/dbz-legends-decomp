# DBZ Legends to CasaEngine project converter

Status: Partial (title screen images and sprites; world, cutscene and project file come with the next tasks of
`openspec/changes/add-casaengine-project-converter`).

## Summary

`custom-tools/DbzLegendsConverter` reads the files extracted from the DRAGON BALL Z LEGENDS disc and writes a
CasaEngine project. Every value comes from the input files or from a constant read at a Ghidra address; nothing
is copied by hand. The generated project lives in `projects/` (ignored by git) because it holds game assets.

```
dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx
DbzLegendsConverter <extracted disc folder> <output project folder>
```

Exit codes: 0 done, 1 usage, 2 missing input file (named in the message, nothing written), 3 generation not
implemented yet, 4 input file with an unexpected layout.

## Code

- `DbzLegendsConverter/ConverterInputs.cs` — the required input files (`TITLE.EXE`, `SUB/TITLE.B`).
- `DbzLegendsConverter/TitleScreenSource.cs` — reads `SUB/TITLE.B` through the shared `TitleBLoader`
  (`custom-tools/DbzLegendsAnalyser/PsxFormats`, ADR-0001) and checks 6 load-script entries, 5 sprite groups,
  every sprite inside a decoded image.
- `DbzLegendsConverter/TitleScreenAssetWriter.cs` — writes the images and the sprites with CasaEngine's writers
  (`EditorAssetWriterService`, `EditorAssetCatalogService`).
- `DbzLegendsConverter/PngEncoder.cs` — RGBA to PNG with .NET's `ZLibStream`; the engine only saves PNGs from a GPU
  texture.
- `DbzLegendsConverter/Ids.cs` — name-based UUID v5 ids, so two runs give the same ids.

## Title screen images and sprites

- Images: `Images/title-background.png` (320x240, load-script entries 0 and 1) and `Images/title-logo-ui.png`
  (256x256, entries 2 and 3), each with its `.texture` (point sampling, clamp). The 256x128 memory-card atlas
  (entries 4 and 5) is used by no title sprite and is not written.
- Transparency follows the console: a texel whose CLUT colour is 0x0000 is transparent, whatever its index
  (`PsxImageDecoder.PsxImageFormat.HardwareTransparency`; rule recorded in
  `custom-tools/PsxSdkMonogame/PsxSdkMonogame/LibGpu.cs`, correction of 2026-08-01). In the logo atlas this makes
  index 144 transparent (25 603 texels) as well as index 0. The TITLE.B viewer still uses the index-0 convention.
- Sprites: one `Sprites/title-<group>-<n>.sprite` per TITLE.B record (11). The rectangle is the record's UV
  resolved in its atlas, the size is the record's width and height, and the origin is
  `(128 - localX, 128 - localY)`: `DrawSpriteGroup` @ 0x80048F88 puts the quad's top-left corner at
  `(localX - 128, localY - 128)` from the group origin (`DbzLegendsRemaster/TITLE_EXE/SpriteRenderer.cs`). An
  entity placed at its group origin therefore draws the sprite where the game does.

## Limits

- `Texture` has no constructor taking its own id, so each run gives the textures new ids, and the sprites that
  name them change too. The PNGs are byte-identical from run to run.
