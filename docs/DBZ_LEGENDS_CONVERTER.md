# DBZ Legends to CasaEngine project converter

Status: Partial (the animated title screen, the 8 battle arenas, the sprites and idle animations of the fighters, and the
battle sounds; the author's checks are open in `openspec/changes/add-casaengine-project-converter`,
`openspec/changes/add-battle-arena-conversion` and `openspec/changes/add-battle-sound-conversion`; the fighters are not
placed in a world yet, see `openspec/changes/add-fighter-sprite-conversion`).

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
unexpected layout, title constants that do not make whole states, battle sizes that cannot be used, or an idle state that is
not the expected one (nothing written).

## Code

- `DbzLegendsConverter/ConverterInputs.cs` — the required input files (`TITLE.EXE`, `SUB/TITLE.B`, `VS.EXE`,
  `STG/STG1TX.B` to `STG/STG8TX.B`, `CHR_DATA/EFF_AUTO.B`, the 36 archives of `AT1` and `AT2` that `VS.EXE` names, and
  `SOUND/ABTL.B`, `ATB.B`, `CHSE.B`, `CR.B` and `BGM.B`).
- `DbzLegendsConverter/TitleScreenSource.cs` — reads `SUB/TITLE.B` through the shared `TitleBLoader`
  (`custom-tools/DbzLegendsAnalyser/PsxFormats`, ADR-0001) and checks 6 load-script entries, 5 sprite groups,
  every sprite inside a decoded image.
- `DbzLegendsConverter/TitleScreenAssetWriter.cs` — writes the images and the sprites with CasaEngine's writers
  (`EditorAssetWriterService`, `EditorAssetCatalogService`).
- `DbzLegendsConverter/TitleScreenLayout.cs` — where the game draws each group and the two bands, in screen pixels, and
  how far away the entrance starts them. Writes the band image and sprites.
- `DbzLegendsConverter/TitleScreenTimeline.cs` — the frame counts of the title states and their duration in seconds.
- `DbzLegendsConverter/TitleScreenUiWriter.cs` — the title UI screen (`.uiscreen` and XAML) and the UI input mapping.
- `DbzLegendsConverter/ProjectWriter.cs` — the whole project: assets, screen, empty world, `AssetInfos.json`, project
  file (`ProjectSettingsHelper.Save`).
- `DbzLegendsConverter/PngEncoder.cs` — RGBA to PNG with .NET's `ZLibStream`; the engine only saves PNGs from a GPU
  texture.
- `DbzLegendsConverter/TitleExeConstants.cs` — the title screen's animation values, read from `TITLE.EXE` and
  checked instruction by instruction.
- `DbzLegendsConverter/PsxExecutable.cs` — reads values by address in a PSX executable and refuses it when an
  instruction is not the expected one. Shared by the `*ExeConstants` classes.
- `DbzLegendsConverter/VsExeConstants.cs` — the arena, camera, frame rate and fighter values of `VS.EXE`.
- `DbzLegendsConverter/BattleArena*.cs` — the battle arenas: source files, pictures, models, camera, worlds, writer.
- `DbzLegendsConverter/Fighter*.cs` — the fighters: source archives, sprite sheet, writer.
- `DbzLegendsConverter/BattleSoundConstants.cs` — the sound values and tables of `VS.EXE`: notes, volumes, pitches, reverb.
- `DbzLegendsConverter/BattleSoundSource.cs` — reads the sound banks through the shared `VabLoader`, `AdpcmDecoder` and
  `SeqLoader` (`PsxFormats`), and lists the sounds and the sequences.
- `DbzLegendsConverter/ShortSound.cs`, `PsxPitch.cs`, `AdsrEnvelope.cs` — a sound effect or a voice: rate, loudness, loop.
- `DbzLegendsConverter/SequenceRenderer.cs` — plays a sequence ahead of time into a stereo sound.
- `DbzLegendsConverter/BattleSoundWriter.cs`, `WavFile.cs` — the `.wav` files, the `.sound` assets and their catalog entries.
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
  resolved in its atlas, w - 1 by h - 1 texels for a record of w by h: the console draws it with texture coordinates
  u0 to u0 + w - 1 (`SpriteRenderer.cs`, inclusive-edge UV) and never shows the last column and row. The origin is
  `(128 - localX, 128 - localY)`: `DrawSpriteGroup` @ 0x80048F88 puts the quad's top-left corner at
  `(localX - 128, localY - 128)` from the group origin (`DbzLegendsRemaster/TITLE_EXE/SpriteRenderer.cs`). The 128
  is read from `TITLE.EXE` (`LocalOriginBias`, see "Title screen constants"). An
  MGUI `Image` does not apply this origin: `TitleScreenLayout` computes the top-left corner instead.

## Title screen layout

The title screen is a UI screen, `Screens/title.uiscreen` with `Screens/title.xaml`, opened by the project
(`FirstScreenName`) over an empty black world that holds only a 2D camera (`TitleScreen.world`). The virtual resolution
is 320x240 (`IntegerFit`, `ScaleUI`).

- One `Canvas` per part, back to front: `backgroundLeft`, `backgroundRight`, `bandUpper`, `bandLower`, `logo`,
  `copyright`, `pressStart`. Each holds the `Image` of its sprites at their final place, so a slide moves one element.
- Placement: a group origin is on screen at `(0xa8 + x / 2, 0x80)`, where x is the group's x from
  `UpdateTitleScreen` (`TitleScreenLayout.GroupX`). The factor 1/2 (`GroupProjectionScale`) is measured, not derived
  from the GTE registers: a composite of the final layout built from the generated files against a PCSX-Redux capture
  of the title screen gives a mean absolute difference of 11.5 / 11.3 / 8.7 (RGB) for 1/2, against 43 to 81 for 1/4,
  3/4 and 1.
- Size: each `Image` fills the record's w by h pixels (`Stretch="Fill"`) with the w - 1 by h - 1 texels of its sprite, as
  the console does. The running game then differs from the capture by 0.29 / 0.27 / 0.26, against 11.54 / 11.29 / 8.70
  with the whole rectangle drawn 1:1.
- Start: the logo and the upper band 320 pixels to the left, the copyright and the lower band 320 pixels to the right,
  PRESS START at opacity 0.
- Bands (design, decision 9): `UpdateTitleScreen` uploads one 0xFFFF texel to VRAM (0x180, 0xfe) with
  `LoadImageInVram` @ 0x800220A4; here a white `Images/title-band.png` (320x88) and two sprites, 320x88 at y 0 and
  320x52 at y 0xbc, drawn with `BlendType="Subtractive"` and the colour 191 (0x60 / 0x80 of 255).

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

## Title screen animation

`TitleScreenUiWriter` turns the state machine of `UpdateTitleScreen` @ 0x80021E28 into the commands and the animation of
the `.uiscreen`, every duration in seconds (frames / `TitleExeConstants.FramesPerSecond`):

- `Open`, the `on_open_command`:
  1. state 1, fade in 0 to 0x80 by 8, 16 frames: `fade_screen` from black, above the UI;
  2. state 2, slide 0x280 by 0xa0, 4 frames: one `animate` of `RenderTransform.Translation` for the logo, the
     copyright and each band, delayed by state 0 (one frame) and the fade;
  3. `wait_animations`, which also holds the inputs: Start does nothing before state 3, as in the game;
  4. `play_animation` of `Blink`.
- `Blink`, state 3: 25 rounds of 8 frames hidden and 8 shown on the element `pressStartBlink`, then the one-frame tail:
  the 0x191-frame idle limit. Its end runs `Exit`.
- `Exit`, state 4: `pressStart`, the parent of the blinking element, goes to opacity 0 at once; then `fade_screen` to
  black, 16 frames, `wait_fade` and `close_screen`, which cancels the blink.
- `ui-input.buttonsMapping`, the project's `UIInputMapping`: `start` = game pad one Start, or Enter on the keyboard (a
  choice of the converter), runs `Exit`. It also binds the six navigation actions the engine requires (`Submit`,
  `Cancel`, four directions) to MGUI's default inputs; nothing on the title screen uses them.

Each half of a blink round sets its opacity when it begins, not when it ends: MGUI (`UISequenceAnimation`) does not start
a child placed at the very end of an iteration that repeats.

`TitleScreenTimeline.From` refuses constants whose steps do not divide their distances, a band slide that does not
match the group slide, or an odd toggle count.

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

## Battle arenas

Each arena is a 3D world, `Arenas/arena-1.world` to `Arenas/arena-8.world`. The project still starts on the title screen.
To see an arena: open the project in CasaEngine.Editor, open the world from the `Arenas` folder of the content browser,
then press Play. The edit view opens near the origin, on the ground: move back, or use Play.

- Axes and scale: one game unit is one world unit, (x, y, z) becomes (x, -y, -z)
  ([ADR-0004](decisions/0004-one-game-unit-is-one-world-unit.md)).
- Pictures: read from `STG/STGxTX.B` ([format](STG_TX_FILE_FORMAT.md)). The pictures are whole: 64x64 for the ground,
  256x128 for the two backdrop views side by side. The console never draws the last row and column of each quad, but they
  continue the drawing in the 8 arenas, so they are kept.
- `ground`: a square at height 0, half side 3072, whose picture repeats from the middle. A pixel keeps its size in the game, 31 for 256
  units, so the picture covers 528.5 units.
- `backdrop`: a cylinder seen from the inside, with 8 pairs of views in a turn. The game's strip is 2385 units from the
  middle for the opening camera, from y = -28 to 868, drawn over the ground. The cylinder stands on the ground instead
  (radius 2275.7, height 870.4), where its foot and its top are on the same screen lines straight ahead. The last row of
  the picture is under the ground.
- Sky: the background colour of the world, from the table at 0x80082C30, kept to 5 bits per component like the pictures.
- Ground brightness: the game multiplies the ground colour by about 1 + depth / 8192, at most by 2. A linear
  fog replaces it: the mean ground colour with an intensity of 8, from 0 to 8192 units, with a maximum opacity of 1/7.
  The material of the backdrop ignores the fog (`disable_fog`), because the game brightens the ground only.
- Window: each arena world declares `"virtual_resolution": { "mode": "Window" }`, so it uses the whole window at its real
  size. The vertical field of view keeps the framing of the game and a wider window shows more of the backdrop. The menus
  keep the 320x240 display of the project.
- Camera: 26.4 degree vertical field of view, picture shifted down by 0.4958 of its height (projection centre on line
  239), 1568 units from a point 352 units above the middle, 22.5 degrees down. `Arenas/arena-opening-camera.cutscene`,
  shared by the 8 worlds, turns it around in 34.2 seconds, without end.

Measured on arena 4 against PCSX-Redux captures (2026-12-23, three frozen angles, 320x240): the ground framing matches to
half a pixel, the backdrop is within 2 pixels in width and its foot within 3 lines at the centre of the picture.
Halfway up, the backdrop is 3 lines lower than in the game, because the console does not correct the perspective of its
textures. Known differences:

- the foot of the backdrop is curved, 8 to 10 lines lower near the sides of the picture, and the mountains there are up to 9
  pixels off in width (18 lines lower at the sides of a 16:9 window): the game draws a flat strip that always faces the camera. This is accepted for now and will be
  reviewed with the battle camera;
- the mean colour of the ground is within 7 levels of 255 of the game (arenas 1, 4 and 8, three angles, four distances);
- the pattern of the ground has less contrast than in the game, even without fog (arena 1: 12.5 against 17.2). Open
  question, not studied yet.

## Fighters

Each of the 36 archives ([format](AT_FILE_FORMAT.md)) gives a folder `Fighters/<code>/`, named with its file code in lower
case: the names of the fighters are not known. See [ADR-0005](decisions/0005-fighters-are-directional-sprites.md).

- `<code>.png` and its `.texture`: 15 pictures, one column per view from the back (0) to the front (4). The pictures are
  whole: the console never drew their last row and column, but these hold the drawing (author decision of 2026-12-23).
- `<code>-view<v>-image<i>-group<g>.sprite`: 25 sprites, numbered as in the archive. The origin is the ground point under
  the fighter. In the air one picture moves up and down: several sprites share its pixels.
- `<code>-idle-ground-view<v>.anim2d` and `<code>-idle-air-view<v>.anim2d`: the two idle animations, looping in 0.4012
  second, with 2 and 4 pictures.

Durations: a picture stays for its delay + 1 steps, at 59.826 / 3 steps per second. Measured in PCSX-Redux on 2026-12-23:
24 vertical blanks per loop, on the ground and in the air, in a calm scene. A busy fight is not measured.

The converter checks the start of the animation stream 0 at 0x80102078, byte by byte: it chooses the sequences and the
delay rows of the idle state.

## Battle sounds

2168 `.sound` assets that play 2013 `.wav` files, under `Sounds/` ([study](BATTLE_SOUND_STUDY.md)). Nothing plays them in
the project yet: to hear one, double-click its `.sound` in the content browser of CasaEngine.Editor, then press Play.

| Folder | Names | Source | Bus, volume |
|---|---|---|---|
| `Sounds/Cues` | `battle-cue-01` to `22` | `ABTL.B` | Sfx, 0.50 |
| `Sounds/FighterVoices` | `fighter-bank-01-tone-1` to `fighter-bank-29-tone-7` | `ATB.B` | Voice, 0.44 |
| `Sounds/SuperAttacks` | `scene-01-tone-1`… (63 scenes) | `CHSE.B` | Sfx, 1: the script of the scene sets it |
| `Sounds/VoiceClips` | `voice-clip-0000` to `1642` | `CR.B` | Voice, 1 |
| `Sounds/Music` | `sequence-00` to `18` | `BGM.B` | Music, 1, streamed |

- Numbers, not roles: no role is proved for enough sounds. Clips and sequences keep the game's number, from 0.
- Sound effects and voices are mono, at the rate of the game rounded to 1 Hz. A rate under 8000 Hz is doubled until it is
  accepted by the audio backend, with the same pitch and duration.
- The attack and the decay of a sound are in its file. Its release is not: a sound that is stopped needs a fade.
- A looped sound effect holds its lead, then one turn to repeat, given by `loop_start_sample`.
- Two sounds with the same sample, rate and envelope share one file, named after the first one.
- Music: the sequence is rendered with its instruments and the reverb of the game
  ([ADR-0010](decisions/0010-battle-music-is-rendered-to-audio-files.md)). The file holds the start, the loop and the loop
  again; it repeats from the second turn, which already holds the end of the first one. Sequence 8 is the battle music
  seen in the game; 0 to 7 belong to super attacks.

Measured against two PCSX-Redux captures (2026-12-23): the battle music is 0.17 % faster than in the game (56.10 s per loop
against 56.20) and within 0.5 dB up to 5000 Hz, then up to 1.6 dB brighter. The sound effects and the voices have the right
level but more treble than the game: the console dulls a sound of 11025 Hz by 3 dB at 2500 Hz and 10 dB at 4750 Hz.

## Limits

- The loop start of a sound effect needs the engine's software audio backend, the default one: the MonoGame backend
  repeats the whole file (CasaEngine ADR-0410).

- The 2D camera's component id and the world id change from run to run (no id constructor; author decision of
  2026-12-22: no CasaEngine change).

- The ids of the arena materials, models, worlds and cutscene also change from run to run, for the same reason.
- `Texture` has no constructor taking its own id, so each run gives the textures new ids, and the sprites that
  name them change too. The PNGs are byte-identical from run to run.
