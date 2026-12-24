# VS mode: from the mode menu to the battle, and back

Study of 2026-12-23 for the OpenSpec change `add-vs-character-select`. Sources: read-only Ghidra decompilation, bytes of
`SELECT.EXE`, `VS.EXE`, `SUB/USAGI.B`, `SUB/VSEXT.B` and `FACE.B`, and the decoded pictures. The three
menu screens and the result screen were then compared with the game in PCSX-Redux (sections 1, 2 and 7). Levels: CERTAIN (read in the code or the bytes), PROBABLE, UNKNOWN.

Positions are measured from the centre of the 320×240 screen (160,120). Menu durations use the measured rate of
59.826 pictures per second (see [MODE_SELECT_STUDY.md](MODE_SELECT_STUDY.md)).

## 1. Choice of the VS mode — CERTAIN

`RunVsModeScreen` 0x80030EF8, build `FUN_8002a178`, exit `FUN_8002a6f8`, list `RunListSelect` 0x80033D34.

- Three rows: "1P VS 2P" (0), "1P VS COM" (1), "COM VS COM" (2), under the title VSバトル.
- The cursor starts on row 0. If it is on row 0 and the second pad is absent (`GetPadStatus(1) != 0`), it moves to row 1.
  Row 0 can still be chosen. The cursor is kept while `SELECT.EXE` stays loaded.
- Both pads act. Up and down loop, Circle confirms, Cross goes back to the mode menu.
- The band (`menu-band`, at 40,0 of the screen) and the logo (`menu-logo`) of the mode menu stay on this screen and on
  the next one: the band behind the title, the rows and the panels, the logo in front.
- The rows that are not chosen are drawn at 60/128 of their colour, the background at 124/128.
- Entry: 32 pictures (0.535 s). The other elements of the mode menu slide out, the title and the rows widen to 3× in 24
  pictures and come back to 1× in 8, the background fades in from black. Cancelling plays 32 pictures the other way.

| Element | Texture | Centre | Size | CLUT |
|---|---|---|---|---|
| Title | page 0xD, u 0, v 0 | 8, −76 | 224×40 | 0x170, 0x1FD |
| Rows | page 0xD, u 0, v 0xB8 / 0xD0 / 0xE8 | 4, −20 / 8 / 36 | 152×24 | 0x170, 0x1FD |
| Background | pages 0x15 (256 wide) and 0x17 (64 wide), 8 bits | full screen | 320×240 | 0, 0x1F2 |

## 2. Choice of the teams — CERTAIN

`RunVsTeamSelect` 0x80031E98.

- Two rows of three places, then a fourth column, 設定終了 ("settings done"). A place is empty (drawn ✕) or holds a character.
- Left and right move between the four columns, without looping. Down gives the next character, up the previous one;
  the list loops through "empty". A character already held by any of the six places is skipped: no duplicate, in a team
  or between teams.
- Circle acts only on the fourth column, and only if the row holds at least one character. A team has one to three members.
- Mode 0: each pad owns one row, at the same time. The screen ends when both rows are confirmed. Cross takes back the
  confirmation of its own row; if no row is confirmed, it leaves the screen.
- Modes 1 and 2: pad 1 fills row 0, then row 1, so the player chooses the team of the AI. Cross on row 1 goes back to
  row 0; Cross on row 0 leaves the screen.
- A held direction repeats after 13 pictures (0.217 s), then every 5 (0.084 s).
- The places are kept from one visit to the next while `SELECT.EXE` stays loaded.
- No name is shown. No sound is played: the only callers of `PlaySoundEffect` 0x80025088 are in the sound test.
  The menu music (track 3) goes on.

| Element | Texture | Centre or corner | Size |
|---|---|---|---|
| Row panels | page 0xD, u 0, v 0x88, CLUT 0x170, 0x1F9 | x 8, y −48 / 8 | 256×48 |
| Plates 1P, 2P, COM | u,v 0x98,0xB8 / 0x98,0xD8 / 0x69,0x68 | x −120, y −40 / 16 | 56×32 |
| Places | portraits, or ✕ at u 0x38, v 0x58 | x = 48 × column − 64, y = 56 × row − 24 | 48×48 |
| 設定終了 | u 0, v 0x58 | column 3 | 56×48 |
| バトルスタート | u 0, v 0x28, CLUT 0x170, 0x1FF | 0, −24 | 256×48 |

The active place has its normal colour. The others are darker: 48/128 for a place never visited, 64/128 for a place the
cursor has left. The project keeps one dimmed level, half.

Comparison with the game, 2026-12-23: the sprite table 0x800654EC, read in PCSX-Redux, gives the positions, sizes, texture
pages and palettes of this study. The pictures the converter writes, put together at 320×240, were compared with captures
of the mode screen and of the team screen (three captures): of 68 300 pixels, none differs by more than 2 levels of 31.
The corner of the logo was left out.

Animations: mode rows shrink (10 pictures, 0.167 s), panels grow (10), plates fade in (16, 0.267 s), portraits fade in
(12, 0.201 s), 設定終了 fades in (4, 0.067 s). Once confirmed, バトルスタート widens in 22 pictures (0.368 s).
Going back: panels shrink in 10 pictures, rows grow back in 32.

Departure, `FUN_8002cc04`, read again in the disassembly: 148 pictures with バトルスタート, 2.474 s.

- One picture without the balls, then 30 pictures (0.501 s) in which the seven balls turn around the centre and close in:
  angles 0, 50, … 300 (table 0x80020638) plus 15 degrees a picture, radius 260 minus 8 a picture, scale 3 minus 350/4096.
- Three pictures without the balls, then 92 pictures (1.538 s). Balls 2 to 7 leave the centre one after the other, 8
  pictures apart, at 0, 60, … 300 degrees: radius 20 plus 12 a picture, scale 1 plus 400/4096. From picture 48 the first
  ball grows in the centre at the same speed, up to 22 096/4096: it covers the screen.
- The music then stops and `VS.EXE` is loaded.

## 3. The 35 characters of the list and the 38 fighters — CERTAIN

- Order of the list: table 0x800206CC, 35 bytes, compared with the file:
  1 4 14 15 9 20 25 24 22 23 21 2 26 13 10 30 31 28 29 27 5 35 36 6 8 12 37 32 18 3 7 16 33 17 34.
- Portrait of each entry: table 0x800206A8, 35 bytes. Pictures: record 18 of `USAGI.B`, 35 pictures of 48×48, 4 bits.
  Palette at x = 0x100 + (n % 7) × 16, y = 0x1FB + n / 7.
- These portraits are the faces of `FACE.B`, with one exception on the disc itself: number 37 has the same palette but 14
  of its 2304 texels, on the chin, are different.
- `VS.EXE` has 38 entries (archive table 0x80083320). Missing from the list: **11, 19 and 38**.
- These three share the face of another entry, byte for byte in `FACE.B`: 11 = 10, 19 = 9, 38 = 13. 19 uses the archive
  of 9 (`VG.B`); 11 uses the archive of 37 (`VGI.B`); 38 has its own archive (`TRA.B`), 13 uses `TRF.B`.
  Their forward speeds differ by one unit from the entries they look like or share an archive with.
- They are therefore variants the VS mode does not offer. Where the other modes use them is UNKNOWN.

## 4. What limits the list — CERTAIN

The halfword 0x801FF002 gives a tier. Table 0x80055A68 (5 10 12 19 22 28 32 34) is the highest index allowed, so 6, 11,
13, 20, 23, 29, 33 or 35 characters. The value is the progress of the story mode:

| Writer | Effect |
|---|---|
| Boot, `SLPS_003.55` 0x800216AC | 0 |
| `UpdateTitleScreen`, `TITLE.EXE` 0x80021F1C | highest value among the valid saves of the memory card |
| `RunDemoModeScreen`, `SELECT.EXE` 0x80030E64, 0x80030EB0 | value of the chosen save |
| End of a stage, `FUN_80029a98` | plus one |
| Way to the ending, 0x80031C78 | 7 |

## 5. The arena — CERTAIN

`VS.EXE` calls `srand` (0x800621AC) with the value `InitHeap` leaves in a0, 0x20004, then `InitBattleStageAssets(rand() & 7)`
(0x800623EC, 0x800623F4). The formula of the BIOS gives 9203, so 3: **always the fourth arena**, `STG4TX.B`. Two save states
show this arena too. Not checked: that no other `rand` runs between the two calls; the result agrees with the save states.

## 6. Values handed to the battle — CERTAIN

Mode at 0x801FF100, the six characters at 0x801FF102 to 0x801FF10C (0 = empty). Difficulty at 0x801FF01C.
`SelectFighterCommand` 0x80049F54 reads the mode: 0 = pads 1 and 2, 1 = pad 1 against the AI, 2 = AI only.
Mode 1 also uses wider bounds, ±20000 (0x800512CC).

## 7. After the battle — CERTAIN

`RunBattleHandback` 0x800578E0 gives the result: 3 "1P" (team 1 wins, modes 0 and 1), 4 "2P" (team 2 wins, mode 0),
5 "COM" (all other cases). `RunSubScreenTransitionTask` 0x80029200 fades to white and loads `SUB/VSEXT.B`. The task
0x800313F4 shows a picture of the fighters, and "1P", "2P" or "COM" above "WIN".

- Entry of the words, measured: one step every 3 vertical blanks (0.05 s). The two words start 128 pixels away from their
  place vertically, the winner above and "WIN" below, and come closer by 16 a step, while their depth goes from 4096 to 0
  by 512: 8 steps, 0.4 s. Their size does not change. The picture behind lights up from black, by 16 levels of 128 a step,
  from step 5 to step 12: the entry ends after 0.6 s. (Code: `DrawSpriteGroup` takes this value as z, and the picture has
  the level 0x80 minus the measured value.)
- Method: PCSX-Redux without a window, a Lua listener on the vertical blank, a save state in a battle, and the state of the
  hand-back task forced at vertical blank 5, then 48. Both runs give the same values, step by step.
- Places on the 320×240 screen: "1P" and "2P" at 134, 72; "COM" at 112, 72; "WIN" at 96, 120.
- The console shows the whole picture about 7 pixels to the left, with a black strip at the right from x = 313. This
  comes from its display setting; the project does not reproduce it.
- Music: track 5 of the disc (`FUN_800605d8(4, 5)`), played once: the flag 2, which plays a track again, is not set.
  Its file ends with `(3).wav`, by the rule "file (n) is track n + 2" of [OPTIONS_AND_SAVE_STUDY.md](OPTIONS_AND_SAVE_STUDY.md).
- START on either pad fades to white and leads to `TITLE.EXE` (`RunExitToExecutableTask` 0x80031B5C, destination 3).
  The game offers no rematch and no way back to the choice of the characters.

`VSEXT.B`: word 0 = offset of the table of sprite groups (0x10C), word 1 = offset of the table of records (8). Four records
in the layout of the arena files:

| Record | Content |
|---|---|
| 0, raw | background, 8 bits, 320×240, at 320, 0 of the video memory |
| 1 | its palette, 256 colours, at 0, 480 |
| 2, LZSS | letters, 4 bits, 256×96, at 512, 0 |
| 3 | their palette, 16 colours, at 0, 481 |

Six sprite groups at 0x7C, 0x94, 0xAC, 0xC4, 0xDC and 0xF4: 0 and 1 the background, 2 "1P", 3 "2P", 4 "COM", 5 "WIN".
