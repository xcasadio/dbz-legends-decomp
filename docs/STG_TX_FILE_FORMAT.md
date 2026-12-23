# STGxTX.B file format

Battle arena images, `STG\STG1TX.B` to `STG\STG8TX.B`. The layout is the one the game's loader reads, `VS.EXE` @ 0x80061BD8,
checked on the 8 files. Reader: `custom-tools/DbzLegendsAnalyser/PsxFormats/StgTxLoader.cs`.

## Layout

All values are little-endian. The file starts with a `u32` record count, followed by that many records of 28 bytes.

| Word | Content |
|---|---|
| 0 | Kind: 0 = LZSS-compressed, 1 = raw |
| 1 | Data offset, from the start of the file |
| 2, 3 | x and y in video memory |
| 4, 5 | Width in 16-bit words, and height |
| 6 | 1 for a CLUT, 0 for an image |

The data of the first record starts right after the table.

## Records used by the arena

| Content | Position | Size | Format |
|---|---|---|---|
| Ground picture | (704, 0) | 16 x 64 words | 4 bits per pixel, 64 x 64 |
| Ground CLUT | (0, 482) | 16 words | 16 colours |
| Backdrop views | (960, 0) | 64 x 256 words | 8 bits per pixel, two 128 x 128 views, one above the other |
| Backdrop CLUT | (0, 484) | 256 words | 256 colours |

The console never draws the last row and column of a ground cell (texels 31 and 63) nor of a backdrop view (texel 127):
the texture coordinates stop on them (0x8004165C, 0x80041CB4). They still belong to the drawing, and the converter keeps
them.

## Unknown

- The other records are not described here.
- `STG3TX.B`, `STG4TX.B` and `STG6TX.B` hold at least one other image whose decompressed size differs from its record.
