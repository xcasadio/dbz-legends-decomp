# AT1 and AT2 file format

Fighter archives, `AT1\*.B` (19 files) and `AT2\*.B` (17 files). The layout is the one `ActivateFighterInSlot`
(`VS.EXE` @ 0x80027340) and the sprite operations of the animation streams read (0x800554E8, 0x8005574C, 0x80055C6C), checked
on the 36 files. Reader: `custom-tools/DbzLegendsAnalyser/PsxFormats/FighterArchiveLoader.cs`.

The table of file names in `VS.EXE` starts at 0x8008330E + 18 and has 38 names of 18 bytes: `VG.B` and `VGI.B` are there twice.

## Layout

All values are little-endian. The first word is the position of a table of 16 words. In this table and in the ones it leads
to, a value of 0x80000000 or more is an address in `VS.EXE`; below, it is a position in the file.

| Entry | Content |
|---|---|
| 0 to 4 | Images, one table of positions per view: from the back (0) to the front (4) |
| 5 | Groups: a table of positions |
| 6 | Delays: a table of positions, one row of bytes per rhythm |
| 7 to 11 | Sequences, one table of positions per view |
| 12 | Hit segments, always 0x80101D8C |
| 13 | A shared table, always 0x801019D8; no reader was found, its role is unknown |
| 14 | Animation streams; stream 0 is always 0x80102078 |
| 15 | 32 colours; colours 16 to 31 are the first 16 with the translucency bit |

**Images** are LZSS-compressed, 4 bits per pixel, low half of each byte first.

**Sequences** are a frame count on one byte, then three bytes per frame: group, image, hit segments. The file holds no
sequence count: a table ends where the next table or the first group starts. There are 26 to 35 sequences per file, 1066 in
total, with the same image numbers in the five views.

**Delays**: a frame with the delay `d` stays for `d + 1` steps of the game.

**Groups** are a part count (always 1 here), then:

| Bytes | Content |
|---|---|
| 0, 1 | u and v, in the texture page |
| 2, 3 | x and y of the top-left corner; (128, 128) is the ground point of the fighter |
| 4, 5 | CLUT offset |
| 6, 7 | Texture page (bits 0 to 8); bits 12 to 15 give a square size: `(value >> 9) & 0x78` |
| 8 to 11 | Width and height, only when the square size is 0 |
| next 8 | Rotation, padding, x scale and y scale (0x1000 is 1) |

The console never draws the last row and column of an image: the texture coordinates stop on them (`DrawSpriteGroup`
@ 0x80052DB4). In the fighter pictures these pixels hold the drawing (the tip of a foot, of a tail or of a cape), so the
converter keeps them.

## Idle animations

Stream 0, the same for every fighter, plays sequence 0 with delay row 3 on the ground and, when the height is not 0
(0x801020A0), sequence 1 with delay row 1 in the air.

## Images of another size

17 images of sequence 7 (13 in `BU.B`, 4 in `DB.B`) are larger than their group. No decoded stream plays this sequence. The
reader refuses these images only, when they are asked for.

## Unknown

- The names of the sequences, other than the idle ones, and the names of the fighters behind the file codes.
- The role of entry 13.
