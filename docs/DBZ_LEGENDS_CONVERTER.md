# DBZ Legends to CasaEngine project converter

Status: Partial (the animated title screen, the mode select menu, the options screen, the two button screens, the pictures of the VS menus, the settings
of the player, the menu music, the 8 battle arenas, the sprites and idle animations of the fighters, and the battle sounds;
the author's checks are open in `openspec/changes/add-casaengine-project-converter`,
`openspec/changes/add-options-menu-and-saves`, `openspec/changes/add-mode-select-menu`,
`openspec/changes/add-battle-arena-conversion` and `openspec/changes/add-battle-sound-conversion`; the
fighters, see `openspec/changes/add-fighter-sprite-conversion`).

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
not exist, battle sizes that cannot be used, an idle state that is not the expected one (nothing written).

## Code

- `DbzLegendsConverter/ConverterInputs.cs` — the required input files (`TITLE.EXE`, `SUB/TITLE.B`, `SELECT.EXE`, `SLPS_003.55`,
  `SUB/USAGI.B`, `SUB/VSEXT.B`, the files of `tracks/` that end with ` (1).wav` and ` (3).wav`, one each, `VS.EXE`, `STG/STG1TX.B` to `STG/STG8TX.B`,
  `CHR_DATA/EFF_AUTO.B`, `FACE.B` and `OV_CHR_A.B`, the 36 archives of `AT1` and `AT2` that `VS.EXE` names, and `SOUND/ABTL.B`, `ATB.B`, `CHSE.B`,
  `CR.B` and `BGM.B`).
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
- `DbzLegendsConverter/PsxExecutable.cs` — reads values by address in a PSX executable, through the shared `PsxExeFile`
  (`PsxFormats`), and refuses it when an instruction is not the expected one. Shared by the `*ExeConstants` classes.
- `DbzLegendsConverter/SelectExeConstants.cs`, `BootExeConstants.cs` — the options menu's places, sizes and tables, and
  the default options, with the same instruction check (`PsxExecutable.cs`).
- `DbzLegendsConverter/ModeSelectConstants.cs`, `ModeSelectSource.cs` — the places, sizes, steps and tables of the mode
  select menu, with the same instruction check, and its images and sprites.
- `DbzLegendsConverter/ModeSelectMotion.cs`, `ModeSelectOrbit.cs` — when each part of the menu comes and goes, and the path
  of the seven balls.
- `DbzLegendsConverter/ModeSelectUiWriter.cs` — the two UI screens of the mode select menu (`.uiscreen` and XAML).
- `DbzLegendsConverter/MainMenuWriter.cs` — the world of the menus, its music and the cutscene that opens its first screen.
- `DbzLegendsConverter/OptionsScreenSource.cs`, `OptionsAssetWriter.cs` — the images and the sprites of the options
  screens. The writer also writes those of the VS menus.
- `DbzLegendsConverter/VsSelectConstants.cs`, `VsSelectSource.cs` — the places, sizes and tables of the two VS menus, with
  the same instruction check, and their images and sprites.
- `DbzLegendsConverter/VsScreens.cs`, `VsModeSelectUiWriter.cs`, `VsTeamSelectUiWriter.cs`, `VsDepartureMotion.cs`,
  `BattleResultUiWriter.cs`, `FighterRosterWriter.cs` — the screens of the VS mode, the departure for the battle, the result
  screen, and the list of the fighters.
- `DbzLegendsConverter/DefaultsLabel.cs` — the label 初期設定, which the game does not have: two characters of the font
  Yuji Boku drawn over a label of the game. The license of the font is written to `Licenses/` of the project.
- `DbzLegendsConverter/PlayerSettingsWriter.cs` — the settings of the player (`player-settings.userSettings`): the audio
  output, the difficulty and the buttons of both players, with the defaults of `SLPS_003.55`.
- `DbzLegendsConverter/GameInputWriter.cs` — the actions of the fight and of the choice of the teams, with their default buttons
  (`game-input.buttonsMapping`).
- `DbzLegendsConverter/OptionsMessages.cs` — the messages of the save and of the load.
- `DbzLegendsConverter/ButtonScreenMotion.cs`, `ButtonScreenUiWriter.cs` — how the button screen comes and goes, and the
  two button screens.
- `DbzLegendsConverter/OptionsScreenMotion.cs` — how the options screen comes and goes and how the menu input repeats, in
  seconds.
- `DbzLegendsConverter/OptionsScreenUiWriter.cs` — the options UI screen (`.uiscreen` and XAML).
- `DbzLegendsConverter/VsResultSource.cs` — the images and the sprites of the result screen, read by the shared
  `ResultScreenLoader` (`PsxFormats`).
- `DbzLegendsConverter/MenuMusicSource.cs`, `MenuMusicWriter.cs` — the menu music and the music of the result screen.
- `DbzLegendsConverter/VsExeConstants.cs` — the arena, camera, frame rate and fighter values of `VS.EXE`.
- `DbzLegendsConverter/BattleArena*.cs` — the battle arenas: source files, pictures, models, camera, worlds, writer.
- `DbzLegendsConverter/Fighter*.cs` — the fighters: source archives, sprite sheet, animations, preview worlds and duel.
- `DbzLegendsConverter/KiAttackConstants.cs`, `KiAttackSource.cs`, `KiAttackDataWriter.cs` — the ki blasts and the aura:
  the values of `VS.EXE` with their instruction check, everything that is read, and the two documents of the game.
- `DbzLegendsConverter/BattleEffect.cs`, `BattleEffectSheet.cs`, `BattleEffectWriter.cs` — the battle effects: their
  pictures and order, one sheet per effect, the `.vfx`, `.particle` and `.anim2d` files.
- `DbzLegendsConverter/AuraModels.cs`, `AuraWriter.cs` — the three models of the aura, its picture and its ten colours.
- `DbzLegendsConverter/BattleFlight*.cs`, `FlightTrialWriter.cs` — the flight: values of `VS.EXE`, data files, trial worlds.
- `DbzLegendsConverter/GameplayAssembly.cs` — copies the game DLL next to the project.
- `DbzLegendsGame/` — the game DLL ([ADR-0007](decisions/0007-game-rules-live-in-a-game-dll.md)); its tests need no window.
- `DbzLegendsConverter/BattleSoundConstants.cs` — the sound values and tables of `VS.EXE`: notes, volumes, pitches, reverb.
- `DbzLegendsConverter/BattleSoundSource.cs` — reads the sound banks through the shared `VabLoader`, `AdpcmDecoder` and
  `SeqLoader` (`PsxFormats`), and lists the sounds and the sequences.
- `DbzLegendsConverter/ShortSound.cs`, `PsxPitch.cs`, `AdsrEnvelope.cs` — a sound effect or a voice: rate, loudness, loop.
- `DbzLegendsConverter/SequenceRenderer.cs` — plays a sequence ahead of time into a stereo sound.
- `DbzLegendsConverter/BattleSoundWriter.cs`, `WavFile.cs` — the `.wav` files of the battles and their catalog entries.
- `DbzLegendsConverter/SoundAssetWriter.cs` — the `.sound` assets, those of the menus included.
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
  resolved in its atlas, whole, last column and row included, although the console never shows these two
  (`SpriteRenderer.cs`, inclusive-edge UV; author decision of 2026-12-23). Two exceptions: what is out of the image is left
  out (column 65 of `title-background-right-0`), and so is a last column or row that is a stray line, all opaque and of one
  colour (`WithoutStrayLines`: the white line at the right of `title-copyright-0` and `title-copyright-1`). The origin is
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

## Worlds of the title and of the menus

- `TitleScreen.world` is the first world. Start fades out and loads `MainMenu.world` (`change_world`); at the idle limit
  the title fades out and starts again (author decision of 2026-12-23: the demonstration of the game comes later).
- `MainMenu.world` is black. It has a 2D camera and an entity whose `SoundEmitterComponent` plays `menu-music` when the
  world starts. The mode menu and the options screen both open over it, so the music goes on between them and stops with
  the world.
- Its startup cutscene, `Cutscenes/main-menu-start.cutscene`, has one `OpenScreen` action, on `ModeSelect`.
- Three worlds are made the same way for what follows a battle: `VsSelect.world` opens `VsTeamSelect` and
  `ModeSelect.world` opens `ModeSelectReturn` on VSバトル, both with `menu-music`; `BattleResult.world` opens `BattleResult`
  with `result-music`.

## Mode select menu

Two screens show the same menu. `Screens/mode_select.uiscreen` (`ModeSelect`) plays the whole entrance and starts on
Zキャンペーン; `Screens/mode_select_return.uiscreen` (`ModeSelectReturn`) plays the short one and starts on the row its
parameter `row` names, `options` (default) or `versus`. Each has its XAML. The options screen and the choice of the VS mode
go back to the second one.

- Images, from `SUB/USAGI.B`: `mode-sheet` (176x232: title, rows, empty plate), one `mode-portrait-*-sheet` a row (80x48)
  and `mode-ball-sheet` (84x70). The band, the logo and the marble panel are on `menu-sheet`, which the options screen
  uses too. The portrait of the campaign is the first of nine: the others follow the progression, which does not exist yet.
- A row is a `Button` with its dimmed image; its light image and its portrait are two `focus_markers`. Up and down go
  around. Zキャンペーン has no command yet (author decision of 2026-12-23), and Cancel does nothing.
- The entrance lasts 108 game images, 1.805 s, and holds the input until its end. The game moves by groups of four images,
  one long step and three short ones; here each move is even between its first and its last image, at most 9 pixels away
  from the game. The bands slide with the animation `Walls`. The flash is a white layer that fades out evenly in
  the last 8 game images (0.134 s), where the game has four steps of light; the bands and the copies go when it comes.
- The entrance starts on the first frame of the world. Its first action removes the black veil of the title screen.
- The two bands that slide in from the left have `ClipToBounds="False"`: a canvas does not count what is left of it in its
  size, and its clip moves with it.
- `Balls` moves the seven balls on key frames, at most 0.5 pixel away from their path, in a loop of 19.156 s that starts
  again while every ball is out of the screen. The game does not reset the angles there, so its motion repeats later.
- Confirming オプション moves the title, the rows and the panel away in 32 images (0.535 s) while the balls fade out, then
  opens the options screen. The game drives the balls away from the centre and plays the two screens at the same time.
- With the balls left out, the menu rebuilt from the generated files has the 41 452 pixels of two PCSX-Redux captures,
  one on Zキャンペーン and one on オプション.

## Options screen

`Screens/options.uiscreen` with `Screens/options.xaml`. The row オプション of the mode menu opens it, and Cancel goes back
to that menu.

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
- The game also moves the captions of its mode menu during these animations. Here that menu plays its exit before this
  screen opens, and its entrance after this screen closes (author decision of 2026-12-23).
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
  own, so exchanging Circle and Cross does not change them. Each action of the fight also has a key, a choice
  of the project: the game has no keyboard. Both players read the same keyboard in
  the flight trial (see "Flight"); in a battle one player has it.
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

## VS menus

The images and sprites of the choice of the VS mode and of the choice of the teams (`docs/VS_SELECT_STUDY.md`). Each
screen has a class in `DbzLegendsGame.Menus`, named by `screen_class_name`; its data hold the layout and the animations.

- 6 images and 47 sprites from `SUB/USAGI.B`: background, title, rows, panels, plates, cross, 設定終了, バトルスタート and one
  portrait for each of the 35 characters of the list.
- The band and the logo of the mode menu (`menu-band`, `menu-logo`) stay visible on both screens.
- `Screens/vs_mode_select.uiscreen` (`VsModeSelect`, class `VsModeSelectScreen`): three rows. The class chooses the first
  row (the last mode, or 1P VS 2P with two gamepads) and keeps the choice in `GameSession`. The parameter `arrival` (`menu`
  or `teams`) chooses the entrance.
- `Screens/vs_team_select.uiscreen` (`VsTeamSelect`, class `VsTeamSelectScreen`): six places, a cursor for each player. No
  element takes the focus: the class reads the `menu-*` actions of each player in `game-input` and gives them to
  `TeamSelection`. The command `Start` plays the departure, then the class asks the session for the battle.
- The game plays the end of the mode menu and the start of the next screen together; here one follows the other (+0.535 s).
- `Battle/fighter-roster.typeddata`: the 38 fighters, the 35 a player can choose first, in the order of the game, with their
  portrait. `Battle/team-select-settings.typeddata`: the repeat of a held direction, the level of what is dimmed, and the
  fade of the music.

## Result screen

Two images from `SUB/VSEXT.B`: `vs-result-background-sheet` (320x240) and `vs-result-letters-sheet` (256x96). Five sprites:
`vs-result-background`, `vs-result-1p`, `vs-result-2p`, `vs-result-com` and `vs-result-win`. 
`Screens/battle_pause.uiscreen` (`BattlePause`, class `BattlePauseScreen`) is the modal screen of a paused battle: the picture
PAUSE at its place in the game (0x80062A1C), then RESUME, RESTART and FIGHTER SELECT, which are of the project. Start of a
gamepad (the entry `pause` of `ui-input`), Cancel and Escape go on with the battle; Enter confirms the choice.

`Screens/battle_result.uiscreen` (`BattleResult`, class `BattleResultScreen`) shows the winner of `GameSession.LastResult`,
then three buttons with text: REMATCH, FIGHTER SELECT and MODE SELECT. The game has no such choice and goes back to the title.

## Menu music

`Audio/menu-music.wav` is an unchanged copy of track 3 of the disc (`docs/OPTIONS_AND_SAVE_STUDY.md`, 1.6), and
`Audio/menu-music.sound` streams it in a loop, from its start, on the `Music` bus. A file that is not 44.1 kHz, 16 bit,
stereo is refused (exit code 4). `MainMenu.world` plays it.

`Audio/result-music.wav` and `.sound` are track 5 of the disc, the music of the result screen, with the same checks. It is
streamed on the `Music` bus and played once, as in the game. `BattleResult.world` plays it.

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
- Size: one texel a pixel. The two left parts of the copyright are the exception: 160 texels fill the 161 pixels of the
  record, because the right parts start at x 161 and a hole would cut the character 社. The console stretches every sprite
  this way, w - 1 texels over w pixels, so the title differs a little from a capture of the game.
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
     copyright and each band, delayed by the fade;
  3. `wait_animations`, which also holds the inputs: Start does nothing before state 3, as in the game;
  4. `play_animation` of `Blink`.
- `Blink`, state 3: 25 rounds of 8 frames hidden and 8 shown on the element `pressStartBlink`: the idle limit. Its end
  runs `Restart`.
- Two frames of the game are left out, because they only come from the order its code runs in (author decision of
  2026-12-23): the slide started one frame late, for the update state 0 spends on its initialisation, and the idle limit
  (0x191, 401) is one frame after the last toggle (400), the update that changes the state. A limit that is not the end of
  a round, plus this frame, is refused.
- `Exit` and `Restart`, state 4: `pressStart`, the parent of the blinking element, goes to opacity 0 at once; then
  `fade_screen` to black, 16 frames, and `wait_fade`. `Exit` ends with `change_world` to `MainMenu.world`, and `Restart`
  with `open_screen` of the title and `close_screen`.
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

## Battle arenas

Each arena is a 3D world, `Arenas/arena-1.world` to `Arenas/arena-8.world`. The project still starts on the title screen.
To see an arena: open the project in CasaEngine.Editor, open the world from the `Arenas` folder of the content browser,
then press Play. The edit view opens near the origin, on the ground: move back, or use Play.

- Axes and scale: one game unit is one world unit, (x, y, z) becomes (x, -y, -z)
  ([ADR-0004](decisions/0004-one-game-unit-is-one-world-unit.md)).
- Pictures: read from `STG/STGxTX.B` ([format](STG_TX_FILE_FORMAT.md)). The pictures are whole: 64x64 for the ground,
  256x128 for the two backdrop views side by side. The console never draws the last row and column of each quad, but they
  continue the drawing in the 8 arenas, so they are kept.
- `ground`: a square at height 0, whose picture repeats from the middle. Its half side is 4770.6, twice
  the distance of the backdrop, so that no sky shows under the mountains. `ArenaScript` keeps it around the target of the
  camera, by whole pictures: the cameras of the super attack scenes go up to 6238 units from the middle. A pixel keeps its size in the game, 31 for 256 units, so the picture covers 528.5
  units.
- `backdrop`: a flat vertical panel of 7168 units, from y = -28 to 868, with 8 pairs of views in a turn. `ArenaScript` keeps it
  2385 units behind the target of the camera, turned to it, and scrolls its picture
  ([ADR-0008](decisions/0008-arena-backdrop-follows-the-camera.md)). The ground and the panel are in the `Background` render
  layer, the ground first.
- `cloud-1` to `cloud-80`: additive sprites that face the camera, at the places of the table at 0x80082750, from 600 to 1400
  units high, 5 units a pixel. They are always visible: the game hides them during the opening and when both fighters are high.
- Script: each arena world has `ArenaScript`, of the game DLL. It needs the entities `camera`, `ground` and `backdrop`.
- Sky: the background colour of the world, from the table at 0x80082C30, kept to 5 bits per component like the pictures.
- Ground brightness: the game multiplies the ground colour by about 1 + depth / 8192, at most by 2. A linear
  fog replaces it: the mean ground colour with an intensity of 8, from 0 to 8192 units, with a maximum opacity of 1/7.
  The material of the backdrop ignores the fog (`disable_fog`), because the game brightens the ground only.
- Window: each arena world declares `"virtual_resolution": { "mode": "Window", "scale_ui": true }`, so it uses the whole
  window at its real size, and its screens keep the 320x240 design resolution of the project (engine ADR-0429). The vertical field of view keeps the framing of the game and a wider window shows more of the backdrop. The menus
  keep the 320x240 display of the project.
- Camera: 26.4 degree vertical field of view, picture shifted down by 0.4958 of its height (projection centre on line
  239), 1568 units from a point 352 units above the middle, 22.5 degrees down. `Arenas/arena-opening-camera.cutscene`,
  shared by the 8 worlds, turns it around in 34.2 seconds, without end. `Arenas/arena-battle-start.cutscene`, with
  which the 8 worlds start, opens the display of the battle, then plays the same shot.

Measured on arena 4 against PCSX-Redux captures (2026-12-23, three frozen angles, 320x240): the ground framing matches to
half a pixel. Known differences:

- halfway up, the console does not correct the perspective of its textures: the backdrop was 3 lines higher
  in the game with the former cylinder, and is not measured again with the panel;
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
  second, with 2 and 4 pictures. The animations of the flight states follow the same names.
- `<code>-<animation>.directionalAnim2d`: the animation to give to a component. It has 8 directions: 5 drawn views and 3
  mirrors, the front first, in the order of the table at 0x80082E24.
- `<code>-preview.world`: the fighter on the ground and in the air, in arena 1, with a camera that turns around it. At its
  distance a pixel of a fighter is a pixel of a picture of 240 lines. The places and the camera are choices.

`Fighters/fighter-duel.world` shows `gkn` and `ghn` at rest in arena 4, at the places and with the framing of the start of a
battle (read in `VS.EXE`); only the turn of the camera is a choice. Nobody moves: to fly, see "Flight".

To see one of these worlds, open it in CasaEngine.Editor and press Play. To start on it with the launcher, use a copy of
`DbzLegends.json`, next to it, whose `FirstWorldLoaded` is the world and whose `FirstScreenName` is empty.

A fighter is an `AnimatedSpriteComponent` in the mode `FaceCamera`, at 1.1428 unit per pixel. Its forward is -Z. Its
`depth_offset` keeps the ground from hiding what is drawn under its feet; it depends on the camera of the world
(`FighterWorldWriter.DepthOffset`). The shadow (`Fighters/fighter-shadow.sprite`, from `CHR_DATA/EFF_AUTO.B`) is an entity of
its own, flat on the ground.

Durations: a picture stays for its delay + 1 steps, at 59.826 / 3 steps per second. Measured in PCSX-Redux on 2026-12-23:
24 vertical blanks per loop, on the ground and in the air, in a calm scene. A busy fight is not measured.

The converter checks the start of the animation stream 0 at 0x80102078, byte by byte: it chooses the sequences and the
delay rows of the idle state.

## Ki blasts, effects and aura

Two documents of values go with the other battle values: `ki-attack-settings.typeddata` (charge, rate of fire, flight,
spread, movement of the aura) and `fighter-ki-attacks.typeddata` (one line for each of the 38 fighter numbers). They are in
seconds, world units and degrees. A third one, `ki-attack-assets.typeddata`, gives the ids of the assets below to the game.

The pictures go to `Effects/`, in three families ([ADR-0014](decisions/0014-three-families-of-battle-effects.md)). They come
from the two pictures and the five palettes of `CHR_DATA/EFF_AUTO.B`.

| Assets | Use |
|---|---|
| `hit`, `guarded-hit`, `combo-hit`, `heavy-hit-left`, `heavy-hit-right` | blows; right spreads to the right of the screen |
| `blast-impact` | a ki blast that touches |
| `charge-spark-1` to `charge-spark-5` | around a fighter that charges, in this order |
| `attack-smoke`, `launch-smoke`, `dust`, `side-dust-left`, `side-dust-right`, `speed-lines` | attacks and movements; right = the fighter goes to the right |
| `ki-blast.directionalAnim2d` | the ki blast: long from the side, round from the front and from behind |
| `charge-flame-start`, `charge-flame`, `hand-glow` (`.anim2d`) | held effects: the start of the flame plays once, the other two loop |
| `aura-motion`, `aura-trail`, `aura-upright` (`.staticModel`) | the aura of a fighter that moves, its trail, and the aura of one that stays |
| `aura-color-0` to `aura-color-9` (`.material`) | the colours of the aura, additive |

- The first group and the smokes are `.vfx` files, each with its `.particle`: one particle that plays its sheet once.
- One picture pixel is 1.125 world units. The flame has its own scale for each fighter.
- The lying models point to -Z, the upright one to +Y. Their scale for a fighter is in `fighter-ki-attacks.typeddata`.
- The game chooses the pictures with small programs. The converter replays each one and checks it whole: it stops when one is
  not the expected one.

- Fighters are drawn nearer to the camera than they are, so that the ground does not hide their feet. The effects are too, by a
  little more. This makes the short effects look slightly larger than in the game.

To see one effect, open its `.vfx` in CasaEngine.Editor. To see everything at once, start `ki-attacks.json` with the launcher:
the ten auras in turn, in two forms, every short effect in turn, and 180 ki blasts, whose time goes to the log.

In the trials of the flight below, the button of the ranged attack (X or Square; A, or Q on AZERTY) held then released sends
ki blasts. The opponent does not react: the rules of the blows belong to the fight. In a battle (`battle.json`), `BattleKi` gives the
six fighters their volleys, auras and sparks. A blast touches the body from the feet to the head, not the physics volume, which is
centred on the feet.

A fighter that loads or fires holds one picture of the state 0x21 (0x80104C70): `shoot-level` (sequence 10), `shoot-low` (11) or
`shoot-high` (12). The aim that chooses the picture is the one that chooses the hand the blasts leave from.

## Flight

Two worlds let one fighter (`gkn`) fly in arena 4, in front of an opponent (`ghn`) that does not move:

| Launch file | World | Opponent |
|---|---|---|
| `fighter-flight.json` | `Fighters/fighter-flight.world` | on the ground |
| `fighter-flight-air.json` | `Fighters/fighter-flight-air.world` | 400 units high |

```sh
dotnet custom-tools/CasaEngineMonogame/CasaEngine.Launcher/bin/Debug/net9.0-windows/CasaEngine.Launcher.dll <output>/fighter-flight.json
```

Start ends the opening shot: the camera goes to the fight in 4 seconds, then the player has the control.

| Order | Gamepad | Key, by its place on a QWERTY keyboard (AZERTY) |
|---|---|---|
| Fly to the opponent, fly back | up, down | up, down |
| Charge the ki | Y (Triangle), held | W (Z) |
| Light the aura | Y, held, then up or down; or Y while flying | the same |
| Put it out | Y | W (Z) |
| Dash up, back, left, right | the direction twice in 0.20 s, with the aura or with Y held | the same |
| Start | Start | Enter |

There is no button to go up or down: a fighter goes up with a dash, or by flying to an opponent that is higher.

- Data: `Battle/flight-settings.typeddata` (common values), `fighter-flight.typeddata` (speeds and ki of each fighter) and
  `stage-settings.typeddata`. They are in seconds, units and degrees.
- Movement: `CharacterControllerComponent` in its flying mode, with a fixed step of 1/60 second. Invisible walls keep the
  fighters in the arena; the shadow stays on the ground.
- Camera: `TargetGroupCameraComponent` keeps both fighters whole in the picture. Its values were calculated:
  the distance differs from the game by 20 % on average. It stops at 2850 units, before a row of clouds that would whiten the
  picture when a blow sends a fighter up.
- The aura gives 1.5 times the speed, for some ki each second. Without ki, a fighter cannot act for 3 seconds.

## Melee

`fighter-melee.json` opens `Fighters/fighter-melee.world`: the same arena and the same two fighters, with the blows. The
opponent does not act. It starts like the flight worlds, with the same keys for the flight.

| Order | Gamepad | Key, by its place on a QWERTY keyboard |
|---|---|---|
| Light attack | B (Circle) | D |
| Heavy attack up, down | up or down, then attack | the same |
| Heavy attack forward | away from the opponent, toward it, then attack | the same |
| Chase, during a heavy attack that hit | up, down or toward the opponent: the direction of the attack | the same |
| Rush, during a light attack that hit | toward the opponent twice, or half a turn, then attack | the same |
| End a chase or a rush | a direction, then attack; after a chase also half a turn, or attack three times | the same |
| Guard | A (Cross), held | S |
| Counter a heavy attack | the direction of the attack, then guard | S |
| Escape | a direction twice, then Y (Triangle) | W |
| Call a teammate | A (Cross) five times in 1 second | S |

- "Toward" and "away" are left or right on the screen. Up and down are the arrows that also fly to the opponent and back.
- Keys and sequences: `game-input.buttonsMapping`. The longest times between two presses are those of the game, in seconds.
- Data: `melee-settings.typeddata` and `fighter-melee.typeddata` in `Battle/`.
- Limits: guard, counter, escape and call need an opponent that attacks, so this world does not show them.
- Sounds: `BattleSounds` plays `battle-cue-*` from the events of the battle, and the shouts from the events of the
  animations (`Voice3`, `Cue13`). No animation that loops has a sound: it would come back at each turn.
- Effects: the animations `forward` and `back` hold the events `Dust`, and `bounce` the events `Smoke`. `FighterEffects` turns
  them, the events of the battle and the state of the fighters into effects; `melee-settings` gives the times of the dust.
  This world does not show them: they belong to the battle.

## Battle sounds

2168 `.sound` assets that play 2013 `.wav` files, under `Sounds/` ([study](BATTLE_SOUND_STUDY.md)). The melee
plays some of them. To hear one, double-click its `.sound` in the content browser of CasaEngine.Editor, then press Play.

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

## Battle teams and display

Code: `BattleRulesConstants.cs` (values of `VS.EXE`, checked instruction by instruction), `BattleRulesDataWriter.cs`,
`BattleHudSource.cs`, `SpriteSheet.cs`, `BattleHudUiWriter.cs` (the screen), `HudTrialWriter.cs` (its trial world).

| Asset | Content | Source |
|---|---|---|
| `Images/battle-portraits` | `face-01-normal`, `face-01-hurt`, `face-01-attacking`, up to `face-38`: 114 sprites of 48x48 | `FACE.B` |
| `Images/battle-hud-pictures` | 32 sprites `hud-*`: panel and "CONNECT" of each team, two bars, seven letters, ten digits, "PAUSE", the two halves of the frame of the gauge, the same brightened for each team, its two colours | `OV_CHR_A.B`; the colours of the gauge are in `VS.EXE` |
| `Screens/battle_hud.uiscreen` | the screen `battle-hud`: panels, POWER BALANCE, banner of the longest chain | places and moves of `VS.EXE` |
| `battle-hud-trial.json` | the project opened in `battle-hud-trial.world`, where the display is tried | a choice of the project |
| `Battle/battle-rules.typeddata` | places, health, POWER BALANCE, K.-O., the fades of the start and of the end, music levels | `VS.EXE` |
| `Battle/battle-hud-settings.typeddata` | speeds of the bars and of the gauge, durations of the faces and of the banner | `VS.EXE` |
| `Battle/default-battle.typeddata` | characters 1, 2, 3 for player 1 against 4, 5, 6 for the AI, arena 4 | a choice of the project |

- The number in the name of a portrait is the number of the character, from 1 (0x8005CBE0).
- A picture that both teams use is written once per team, with its own palette: team 1 is blue, team 2 is red.
- `hud-gauge-team1` and `hud-gauge-team2` hold one period of 128 pixels: the screen repeats them to scroll.
- "CONNECT" and the frame of a full gauge have the brightness the game multiplies them by (0x800594B4, 0x8005C6E4): the UI
  can darken a picture but not brighten it.

### The screen of the battle

`battle-hud` is written for 320x240 and fills the view at a whole factor. The layers of the teams are at the left and right
edges, the gauge at the bottom in the middle, so a wide window moves the panels apart without stretching them. The class
`BattleHudScreen` shows a `BattleHudViewModel` and moves the elements with render transforms only: nothing is laid out again.

- A gameplay mode opens it once it has its model, and implements `IBattleHudSource`:

```csharp
public sealed class MyBattleMode : GameplayMode, IBattleHudSource
{
    public BattleHudViewModel Hud { get; private set; }   // made in Start(), updated and given the events by the mode
}
```

- The screen is not modal and nothing in it takes the focus: a modal screen would take the keyboard from the fighters.
- The places and the durations are in `BattleHudLayout`, with their address in `VS.EXE`.
- The game shows no name of a fighter during a battle, only the heads. The words POWER BALANCE are part of the frame.
- Every panel shows the head of its target, also the small ones, and keeps its ki while it shows a chain (0x8005C048).
- Two details of the game are left out: the panel is not in perspective while it turns over, and a head does not flash for
  a step when its face changes.

To try it without a battle (a script of 18 seconds: chain, change of fighters, full gauge, super attack, K.-O.):

```text
dotnet custom-tools/CasaEngineMonogame/CasaEngine.Launcher/bin/Debug/net9.0-windows/CasaEngine.Launcher.dll <output>/battle-hud-trial.json
```

### Values

- The volumes of the music are relative to its files, which already have the volume of the fight.
- Two values are choices of the project: the 0.05 second of a double K.-O., and the default battle.
- The game asks for the world of an arena with `BattleArenas.WorldPath(number)`: the catalogue compares the text of the
  paths, which have a `\` on Windows.

## Super attack scenes

`SuperScenes` holds the 48 scenes that a character can start ([ADR-0015](decisions/0015-super-attack-scenes-are-baked-to-timelines.md)):
for each one a cutscene, a camera track, the tracks of the two fighters, an effect, and its models and pictures.
`Battle/super-scenes.typeddata` says which scenes each character plays in turn, their damage and the places at the end.

- `SceneEvaluator` runs the programs of the `CH_nn.BIN` file at conversion time, 20 steps a second, and records what is shown.
  `SceneLayers` makes elements of the records, `SuperSceneWriter` writes them as tracks in seconds.
- An element whose corners or colours change one by one becomes one model per pose. An element placed on the screen is put in
  front of the camera, at the distance of the projection.
- A spoken line is busy from its loading to the end of its sound, as in the game (0x8005DA78), and the scenes that wait for it
  wait as long as the converted sound. The time of the disc is not kept.
- The character 36 always plays the scene 51: the group rule also applies to one fighter alone. The scenes 52 and 53 need
  several of them in one team, which a battle refuses.
- Limits: the fighters are drawn after the translucent models; a tint above 1 is cut to 1; the first picture of an animation
  lasts one step more; the random draws are the same each time.

## Limits

- The loop start of a sound effect needs the engine's software audio backend, the default one: the MonoGame backend
  repeats the whole file (CasaEngine ADR-0410).
- A fighter with its aura is not brighter: `AnimatedSpriteComponent` has no colour factor above 1.
- The CasaEngine submodule points to a commit that is not pushed, so a new clone cannot build the converter until it is.

- The 2D camera's component id and the world id change from run to run (no id constructor; author decision of
  2026-12-22: no CasaEngine change).

- The ids of the arena materials, models, worlds and cutscene also change from run to run, for the same reason.
- `Texture` has no constructor taking its own id, so each run gives the textures new ids, and the sprites that
  name them change too. The UI screens, the player settings and the two button mappings
  have the same limit. The PNGs are byte-identical from run to run.
