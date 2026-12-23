# DBZ Legends to CasaEngine project converter

Status: Partial (title screen images, sprites, world and project file; the cutscene comes with the next task of
`openspec/changes/add-casaengine-project-converter`).

## Summary

`custom-tools/DbzLegendsConverter` reads the files extracted from the DRAGON BALL Z LEGENDS disc and writes a
CasaEngine project. Every value comes from the input files or from a constant read at a Ghidra address; nothing
is copied by hand. The generated project lives in `projects/` (ignored by git) because it holds game assets.

```
dotnet build custom-tools/DbzLegendsConverter/DbzLegendsConverter.slnx
DbzLegendsConverter <extracted disc folder> <output project folder>
```

For example `DbzLegendsConverter data projects/DbzLegends` writes `projects/DbzLegends/DbzLegends.json`, which
CasaEngine.Editor opens.

Exit codes: 0 done, 1 usage, 2 missing input file (named in the message, nothing written), 4 input file with an
unexpected layout, or title constants that do not make whole states (nothing written).

## Code

- `DbzLegendsConverter/ConverterInputs.cs` — the required input files (`TITLE.EXE`, `SUB/TITLE.B`).
- `DbzLegendsConverter/TitleScreenSource.cs` — reads `SUB/TITLE.B` through the shared `TitleBLoader`
  (`custom-tools/DbzLegendsAnalyser/PsxFormats`, ADR-0001) and checks 6 load-script entries, 5 sprite groups,
  every sprite inside a decoded image.
- `DbzLegendsConverter/TitleScreenAssetWriter.cs` — writes the images and the sprites with CasaEngine's writers
  (`EditorAssetWriterService`, `EditorAssetCatalogService`).
- `DbzLegendsConverter/TitleScreenWorldWriter.cs` — the title world, through `EditorWorldWriter.SaveWorld(world, entities)`.
- `DbzLegendsConverter/TitleScreenCutsceneWriter.cs` — the title entrance and exit cutscenes and the `title-input`
  buttons mapping, every duration in seconds.
- `DbzLegendsConverter/ProjectWriter.cs` — the whole project: assets, world, `AssetInfos.json`, project file
  (`ProjectSettingsHelper.Save`).
- `DbzLegendsConverter/PngEncoder.cs` — RGBA to PNG with .NET's `ZLibStream`; the engine only saves PNGs from a GPU
  texture.
- `DbzLegendsConverter/TitleExeConstants.cs` — the title screen's animation values, read from `TITLE.EXE` and
  checked instruction by instruction.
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
  `(localX - 128, localY - 128)` from the group origin (`DbzLegendsRemaster/TITLE_EXE/SpriteRenderer.cs`). The 128
  is read from `TITLE.EXE` (`LocalOriginBias`, see "Title screen constants"). An
  entity placed at its group origin therefore draws the sprite where the game does.

## Title screen world

`TitleScreen.world` holds the layout at the start of the entrance; the cutscene moves, tints, shows and hides the
entities.

- Entities: a 2D camera, then one entity per TITLE.B sprite (11) and the two bands, each with a
  `StaticSpriteComponent` root. The project's virtual resolution is 320x240 (`IntegerFit`); the world's clear
  colour is black.
- Placement: a group origin is on screen at `(0xa8 + x / 2, 0x80)`, where x is the group's x from
  `UpdateTitleScreen` (`TitleScreenWorldWriter.GroupX`), then in world units at `(screen x - 160, 120 - screen y)`
  (camera centred on the origin, y up). The factor 1/2 (`GroupProjectionScale`) is measured, not derived from the
  GTE registers: a composite of the final layout built from the generated files against a PCSX-Redux capture of the
  title screen gives a mean absolute difference of 11.5 / 11.3 / 8.7 (RGB) for 1/2, against 43 to 81 for 1/4, 3/4
  and 1.
- Start: the logo 640 group units to the left of its final x, the copyright 640 to the right, PRESS START hidden,
  the upper band one screen to the left and the lower one one screen to the right (`BandStartX`).
- Bands (design, decision 9): `UpdateTitleScreen` uploads one 0xFFFF texel to VRAM (0x180, 0xfe) with
  `LoadImageInVram` @ 0x800220A4; here a white `Images/title-band.png` (320x88) and two sprites, 320x88 at y 0 and
  320x52 at y 0xbc. They are `SpriteBlendMode.Subtractive` with the colour 191 (0x60 / 0x80 of 255), between the
  background (draw order 0) and the text (draw order 2) at equal z (CasaEngine ADR-0131).
- The sprite of each entity is named through `StaticSpriteComponent.Load` with a node of `id`, `name`,
  `local_transform` (identity), `children_component` and `spriteDataName`; the position is then set through
  `LocalPosition`. CasaEngine has no other way to name a component's sprite outside a running game (author decision,
  2026-12-22). The world file itself is written by the engine.

## Title screen constants

`TitleExeConstants.Table` lists 26 values, each the immediate of one MIPS instruction of `TITLE.EXE` (MD5
`a169c7a3df4288a1a03c01a6e807bd7c`). Each entry names the instruction's address as Ghidra shows it in `/TITLE.EXE`
(checked with ReVa `read-memory` on 2026-12-22, and on 2026-12-23 for the three last entries below), its upper half (opcode, rs, rt) and its disassembly. The file
offset is `0x800 + address - t_addr`, `t_addr` read from the PS-X EXE header at 0x18 (0x80020000 here).

- The read refuses a file whose instruction at an address differs; the message names the constant, the address,
  the file offset, the expected and the found bytes.
- addiu and slti immediates are sign-extended, andi and ori zero-extended. The fade-out step is the byte add of
  0xf8, exposed as `FadeOutStep` = -8.
- The values are per-frame steps of `UpdateTitleScreen` @ 0x80021E28 (states: 1 fade in by 8 up to 0x80; 2 slide,
  offset 0x280 down by 0xa0 and band x 0x140 down by 0x50; 3 PRESS START shown and hidden every 8 frames, exit on
  Start (0x800) or after 0x191 frames; 4 fade out by 8), plus the `SetupGeometry` screen offset of `main`
  (0xa8, 0x80) and the `VSync(3)` argument of `RunFrameLoop` @ 0x800587A8. The converter turns them into seconds
  (design, decision 7).
- Three entries give what was a constant of the converter's code (verifier remarks P4 of task 5.1, decided on
  2026-12-23):
  - `LocalOriginOffset`, `ori t0,zero,0xff80` @ 0x80049160 in `DrawSpriteGroup`: the record's local x and y plus
    0xff80, kept on 16 bits, so `LocalOriginBias` = 0x10000 - 0xff80 = 128;
  - `DisplayWidth`, `ori a3,zero,0x140` @ 0x80058854, and `DisplayHeight`, `ori s4,zero,0xf0` @ 0x800587D8: the
    width and height `RunFrameLoop` passes to `SetDefDispEnv` @ 0x80058858 (the height through `s4`, stored as the
    fifth argument in the call's delay slot). They give the project's virtual resolution and the world layout.
- `StartButtonMask` must be the pad's Start bit, 0x800 (`docs/tasks/SDK_PAD_INPUT.md`, pad mask table): the
  converter maps that bit to the gamepad's Start and refuses another one (exit code 4, nothing written).
- The PSX hides PRESS START by moving its quad to 0x250 (0x800221EC). The converter hides it the engine's way, so
  that value is not read.

## Title screen cutscenes

`TitleScreenCutsceneWriter` turns the state machine of `UpdateTitleScreen` @ 0x80021E28 into two cutscenes made of
existing actions, every duration in seconds (frames / `TitleExeConstants.FramesPerSecond`):

- `Cutscenes/TitleScreenEntrance.cutscene`, the world's startup cutscene:
  1. state 0, one frame: background, logo and copyright tinted black;
  2. state 1, fade in 0 to 0x80 by 8, 16 frames: `TintSprite` to white over 16 frames;
  3. state 2, slide 0x280 by 0xa0, 4 frames: `MoveSprite` on the logo, the copyright and both bands, speed
     `|step| x scale x frame rate` (80 x 19.942 px/s for all four);
  4. state 3: `ExitOnInput` on `title-input` / `start` leads to `TitleScreenExit`; then a `Repeat` of 25 rounds
     (`Wait` 8 frames, `ShowSprite` PRESS START, `Wait` 8 frames, `HideSprite`), which is the 0x191-frame idle limit
     with the toggle every 8 frames, plus the one-frame tail;
  5. state 4, fade out by 8, 16 frames: PRESS START hidden, `TintSprite` to black over 16 frames.
- `Cutscenes/TitleScreenExit.cutscene`: the same fade out.
- `title-input.buttonsMapping`: input `start` = game pad one Start, keyboard Enter as the alternative.

`TitleScreenTimeline.From` refuses constants whose steps do not divide their distances, a band slide that does not
match the group slide, or an odd toggle count. Each cutscene passes `CutsceneAsset.Validate()` before it is saved.

## Title screen frame rate

The title screen advances one game frame every 3 vertical blanks, at 59.826 / 3 = about 19.942 frames per second
(`TitleExeConstants.FramesPerSecond`).

- Code: `RunFrameLoop` @ 0x800587A8 calls `VSync(3)` once per iteration (argument at 0x800587F8, read and checked
  as `FrameVSyncInterval`). The other calls in the loop are `VSync(1)`, which returns a counter without waiting.
- Measure (PCSX-Redux, save state 4 on the title screen, 2026-12-22): between two pauses, the libgpu vblank counter
  at 0x8008248C went from 933 to 1135 (202 vblanks) while the title task's idle counter (context +0x52, at
  0x80017D06) and `g_FrameCounter` @ 0x80083504 both advanced by 68. 202 / 68 = 2.97, which is 3 vblanks per frame
  give or take the partial frame at each pause.
- Refresh rate: 59.826 Hz, psx-spx "GPU Timings", "Vertical Refresh Rates", NTSC mode on NTSC video clock,
  non-interlaced (https://psx-spx.consoledev.net/graphicsprocessingunitgpu/). The disc is SLPS (NTSC), and the
  display is non-interlaced: `SetDefDispEnv` @ 0x80074F78 sets `isinter = 0`, and `RunFrameLoop` passes that
  DISPENV to `PutDispEnv` unchanged. PCSX-Redux itself paces NTSC at 60 Hz (`psxcounters.h`, `FrameRate`), which does
  not change the count of vblanks per frame.

## Limits

- The console draws a sprite of width w with texture coordinates u0 to u0 + w - 1 over w pixels, so it stretches the
  texels slightly and never shows the last column (`SpriteRenderer.cs`, inclusive-edge UV). The converter keeps the
  record's w x h rectangle and draws it 1:1, as a modern engine does: parts of some sprites sit one pixel off the
  capture, and the copyright sprites show their last column, a white line at x 160 that the console never displays.
- The 2D camera's component id and the world id change from run to run (no id constructor; author decision of
  2026-12-22: no CasaEngine change).

- `Texture` has no constructor taking its own id, so each run gives the textures new ids, and the sprites that
  name them change too. The PNGs are byte-identical from run to run.
