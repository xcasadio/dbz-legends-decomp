# DBZ Legends to CasaEngine project converter

Status: Partial (the animated title screen, the options screen, the two button screens, the settings of the player and the
menu music; the author's checks are open in `openspec/changes/add-casaengine-project-converter` and
`openspec/changes/add-options-menu-and-saves`).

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
unexpected layout, or constants the converter cannot use: title states that are not whole, a step of 0, a button that does
not exist (nothing written).

## Code

- `DbzLegendsConverter/ConverterInputs.cs` — the required input files (`TITLE.EXE`, `SUB/TITLE.B`, `SELECT.EXE`, `SLPS_003.55`,
  `SUB/USAGI.B`, and the one file of `tracks/` that ends with ` (1).wav`).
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
- `DbzLegendsConverter/SelectExeConstants.cs`, `BootExeConstants.cs` — the options menu's places, sizes and tables, and
  the default options, with the same instruction check (`PsxExecutable.cs`).
- `DbzLegendsConverter/OptionsScreenSource.cs`, `OptionsAssetWriter.cs` — the images and the sprites of the options
  screens.
- `DbzLegendsConverter/DefaultsLabel.cs` — the label 初期設定, which the game does not have: two characters of the font
  Yuji Boku drawn over a label of the game. The license of the font is written to `Licenses/` of the project.
- `DbzLegendsConverter/PlayerSettingsWriter.cs` — the settings of the player (`player-settings.userSettings`): the audio
  output, the difficulty and the buttons of both players, with the defaults of `SLPS_003.55`.
- `DbzLegendsConverter/GameInputWriter.cs` — the actions of the fight and their default buttons
  (`game-input.buttonsMapping`).
- `DbzLegendsConverter/OptionsMessages.cs` — the messages of the save and of the load.
- `DbzLegendsConverter/ButtonScreenMotion.cs`, `ButtonScreenUiWriter.cs` — how the button screen comes and goes, and the
  two button screens.
- `DbzLegendsConverter/OptionsScreenMotion.cs` — how the options screen comes and goes and how the menu input repeats, in
  seconds.
- `DbzLegendsConverter/OptionsScreenUiWriter.cs` — the options UI screen (`.uiscreen` and XAML).
- `DbzLegendsConverter/MenuMusicSource.cs`, `MenuMusicWriter.cs` — the menu music.
- `DbzLegendsConverter/Ids.cs` — name-based UUID v5 ids for the assets whose type takes one (see "Limits").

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

## Options images and sprites

- Images, decoded from `SUB/USAGI.B` by the shared `UsagiBLoader`: `options-background-sheet` (320x240), `menu-sheet`
  (256x240, the page of the mode menu), `options-sheet`
  (256x256), `options-messages` (256x128) and `options-gamepad` (128x80).
- Sprites (51): the background, the band and the logo of the mode menu (`menu-band`, `menu-logo`), the title, the labels (`options-label-*`), the values (`options-value-*`), the values
  once chosen (`options-choice-*`), the button screen (`buttons-*`, `button-action-*`) and the messages (`message-*`).
  `OptionsSprite.Position` is the place of each one on the 320x240 screen once the entrance is over.
- A sprite here is its whole width by height. The console does not draw the last column and row of `menu-logo` and
  `buttons-gamepad`, which it leaves scaled; they are kept, because they belong to the picture (the end of the outline of
  the Z) or are empty.
- An image never has the name of a sprite: a UI screen names its images by their catalog name.

## Options screen

`Screens/options.uiscreen` with `Screens/options.xaml`. The exit of the title screen opens it, on Start or at the idle
limit, and Cancel goes back to the title: a temporary link, held by one `open_screen` action on each side.

- The band and the logo of the mode menu stay in place during the entrance and the exit: BuildOptionsScreen @ 0x8002B2DC
  leaves them alone.
- The four rows are `Button`s that show only images: the label dimmed to half, and the same label at its normal colour as
  the `focus_markers` marker. Up and down move in a loop.
- Every value has a box (`stereoValue`) and a text for when it is chosen (`stereoChoice`). One `selectors` entry
  a row shows the text of the chosen value; left and right change it, in a loop.
- 音楽 and 難易度 change the settings of the player (below) at once. 1P/2P and セーブ/ロード are states of the screen, kept
  until the game closes; 2P needs a second gamepad. Confirming 操作設定 opens the button
  screen of the player.
- `Open` and `Leave` are `animate` actions, one game image a vertical blank (59.826 Hz), 32 images each. A test compares
  every image with the positions of the game.
- The last two labels jump to the top of the screen when they leave, and hardly move: the executable has the steps 1.44 and
  1.76 there (0x8002BEFC, 0x8002BF50), where 14.4 and 17.6 would raise them from their place. It is kept as it is.
- The game also moves the captions of its mode menu during these animations. They belong to that menu and are not here.
- `ui-input.buttonsMapping`: Circle confirms (`B` of a gamepad), Cross cancels (`A`), and a held direction repeats after 13
  images, then every 5 (217 ms and 84 ms).

## Button screens

`Screens/button_config_1p` and `button_config_2p` (`.uiscreen` and `.xaml`), one a player because a screen takes no
parameter. Both are written by the same code and open over the options.

- 11 rows, one a button, are the `input_binding_rows` of the engine on the setting `input.player1` or `input.player2`.
  Confirming a row takes it, confirming another exchanges their actions, and Cancel releases a taken row. A change counts at
  once; only セーブ writes it.
- The row 初期設定, which the game does not have, puts the 11 buttons of that player back (`reset_setting`).
- Right, Left and Start are actions of `game-input.buttonsMapping` that no row changes. The menus have a mapping of their
  own, so exchanging Circle and Cross does not change them. No action of the fight has a key of the keyboard: the game gives
  none.
- The entrance and the exit (32.5 images each) follow BuildButtonConfigScreen @ 0x8002C048 and UnwindButtonConfigScreen
  @ 0x8002C7BC; a test compares them with places read in PCSX-Redux.
- What differs from the game: the values of the options fade under the background instead of sliding out; the line of the
  focused row stays blue and that of the taken row is yellow, the reverse of the game; both rows of an exchange slide to
  the left; every UI gamepad acts, not only that of the player; the gamepad ends at its size (4168/4096 in the game), turns
  from the start of the entrance, and the caption and the lines show as soon as everything is in place, and the title, the
  labels and the rows start with the header. The game is half an image to two images late there, from the order of its code.

## Player settings and messages

`player-settings.userSettings` declares `audio.output` (`stereo`, `mono`), `game.difficulty` (`normal`, `super`,
`potara`), `input.player1` and `input.player2` (the 11 actions of the button screens), with the defaults `SLPS_003.55` writes at boot. The engine reads the file of the player when the game starts,
`%LOCALAPPDATA%/<ProjectName>/UserSettings/settings.json`; a missing or damaged one leaves the defaults.
`audio.output` drives the output of the engine (`engine_target`): `mono` sends the same mix to both channels.

- Confirming セーブ shows セーブ中 for 0.5 s, then writes the file. Confirming ロード shows ロード中 for 0.25 s, then reads it
  again. Both messages are layers of `options.xaml`.
- `options-no-file`, `options-save-failed` and `options-load-failed` (`.uiscreen` and `.xaml`) are modal screens over the
  options, closed by Cancel only. A load that fails changes no value.
- Behind a message the screen is darkened by half, the rate of the semi-transparent box of the game (0x8002826C).
- The engine gives a screen its focus on its third frame: a direction pressed in the first two frames of a message still
  moves the row below it.

Gamepads one and two both drive the menus (`UIGamePads` of the project file).

## Menu music

`Audio/menu-music.wav` is an unchanged copy of track 3 of the disc (`docs/OPTIONS_AND_SAVE_STUDY.md`, 1.6), and
`Audio/menu-music.sound` streams it in a loop, from its start, on the `Music` bus. A file that is not 44.1 kHz, 16 bit,
stereo is refused (exit code 4). Nothing plays it yet: it is for the menu that chooses the mode.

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
  black, 16 frames, `wait_fade`, `open_screen` of the options screen and `close_screen`, which cancels the blink.
- `ui-input.buttonsMapping`, the project's `UIInputMapping`: `start` = game pad one Start, or Enter on the keyboard (a
  choice of the converter), runs `Exit`. It also binds the six navigation actions the engine requires (`Submit`,
  `Cancel`, four directions), which the options screen uses; nothing on the title screen does.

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

## Limits

- Nothing uses the difficulty or the buttons of the players yet: there is no fight in the CasaEngine project.
- The CasaEngine submodule points to a commit that is not pushed (`xcasadio/input-rebinding`), so a new clone cannot build
  the converter until it is.

- The 2D camera's component id and the world id change from run to run (no id constructor; author decision of
  2026-12-22: no CasaEngine change).

- `Texture` has no constructor taking its own id, so each run gives the textures new ids, and the sprites that
  name them change too. `SoundAsset`, the UI screens, the player settings and the two button mappings
  have the same limit. The PNGs are byte-identical from run to run.
