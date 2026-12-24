namespace PsxTools;

/// <summary>
/// PSX raw image decoder — supports 4bpp/8bpp/16bpp with BGR555 CLUTs.
/// Returns RGBA bytes (R, G, B, A per pixel, rows top to bottom), with no graphics API:
/// PsxTools.PsxTextureFactory turns them into a texture for the viewers (ADR-0001).
/// Equivalent of PsxTools2/PsxImageLoader.cs.
/// </summary>
public static class PsxImageDecoder
{
    public enum PsxPixelMode : byte { Bpp4 = 0, Bpp8 = 1, Bpp16 = 2 }

    public sealed record PsxClut(ushort[] ColorsBgr555, int ColorsPerPalette)
    {
        public int PaletteCount => ColorsBgr555.Length / ColorsPerPalette;

        public ReadOnlySpan<ushort> GetPalette(int paletteIndex)
        {
            if ((uint)paletteIndex >= (uint)PaletteCount)
                throw new ArgumentOutOfRangeException(nameof(paletteIndex));
            return ColorsBgr555.AsSpan(paletteIndex * ColorsPerPalette, ColorsPerPalette);
        }
    }

    public readonly record struct PsxImageLayout(int VramWidthWords, int Height);

    /// <param name="HardwareTransparency">Indexed modes only: the PSX GPU rule. A texel is transparent when the CLUT
    /// colour it resolves to is 0x0000, whatever its index, and <paramref name="Index0Transparent"/> is ignored
    /// (PsxSdkMonogame/LibGpu.cs, correction of 2026-08-01). Off by default, which keeps the index-0 convention.</param>
    public readonly record struct PsxImageFormat(
        PsxPixelMode PixelMode,
        bool Index0Transparent = true,
        bool Color0TransparentFor16bpp = false,
        bool HardwareTransparency = false
    );

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>A decoded image: RGBA bytes, 4 per pixel.</summary>
    public sealed record RgbaImage(int Width, int Height, byte[] Rgba);

    private const uint Transparent = 0;

    // Packed as R | G << 8 | B << 16 | A << 24, the byte order R, G, B, A in memory.
    private static uint Bgr555ToRgba(ushort c, bool treatZeroAsTransparent)
    {
        if (treatZeroAsTransparent && c == 0)
            return Transparent;

        int r5 = (c & 0x1F);
        int g5 = (c >> 5) & 0x1F;
        int b5 = (c >> 10) & 0x1F;

        uint r8 = (uint)((r5 * 255) / 31);
        uint g8 = (uint)((g5 * 255) / 31);
        uint b8 = (uint)((b5 * 255) / 31);

        return r8 | (g8 << 8) | (b8 << 16) | (255u << 24);
    }

    private static uint[] BuildPalette(PsxClut clut, int paletteIndex, int neededColors, bool treatZeroAsTransparent)
    {
        if (clut.ColorsPerPalette != neededColors)
            throw new ArgumentException($"CLUT ColorsPerPalette must be {neededColors} for this mode.");

        var pal555 = clut.GetPalette(paletteIndex);
        uint[] pal = new uint[neededColors];

        for (int i = 0; i < neededColors; i++)
            pal[i] = Bgr555ToRgba(pal555[i], treatZeroAsTransparent);

        return pal;
    }

    /// <summary>The colour numbers of a picture at 4 bits per pixel, one byte per pixel: the low half of a byte comes first.</summary>
    public static byte[] UnpackColorNumbers(ReadOnlySpan<byte> packed)
    {
        var numbers = new byte[packed.Length * 2];
        for (int i = 0; i < packed.Length; i++)
        {
            numbers[i * 2] = (byte)(packed[i] & 0x0F);
            numbers[i * 2 + 1] = (byte)(packed[i] >> 4);
        }

        return numbers;
    }

    // ── Main decode ──────────────────────────────────────────────────────────

    /// <summary>
    /// Decodes raw PSX image data into RGBA bytes.
    /// </summary>
    public static RgbaImage DecodeToRgba(
        ReadOnlySpan<byte> raw,
        PsxImageLayout layout,
        PsxImageFormat fmt,
        PsxClut? clut = null,
        int paletteIndex = 0)
    {
        int wWords = layout.VramWidthWords;
        int h = layout.Height;
        int bytesExpected = wWords * h * 2;

        if (raw.Length < bytesExpected)
            throw new ArgumentException($"Raw too small: need {bytesExpected} bytes, got {raw.Length}");

        int widthPixels = fmt.PixelMode switch
        {
            PsxPixelMode.Bpp4 => wWords * 4,
            PsxPixelMode.Bpp8 => wWords * 2,
            PsxPixelMode.Bpp16 => wWords,
            _ => throw new ArgumentOutOfRangeException()
        };

        uint[]? pal = null;
        if (fmt.PixelMode == PsxPixelMode.Bpp4)
        {
            if (clut is null) throw new ArgumentNullException(nameof(clut));
            pal = BuildPalette(clut, paletteIndex, neededColors: 16, fmt.HardwareTransparency);
        }
        else if (fmt.PixelMode == PsxPixelMode.Bpp8)
        {
            if (clut is null) throw new ArgumentNullException(nameof(clut));
            pal = BuildPalette(clut, paletteIndex, neededColors: 256, fmt.HardwareTransparency);
        }

        bool index0Transparent = fmt.Index0Transparent && !fmt.HardwareTransparency;
        uint[] pixels = new uint[widthPixels * h];
        int srcPos = 0;

        if (fmt.PixelMode == PsxPixelMode.Bpp16)
        {
            for (int y = 0; y < h; y++)
            {
                int dstOff = y * widthPixels;
                for (int x = 0; x < widthPixels; x++)
                {
                    ushort c = (ushort)(raw[srcPos] | (raw[srcPos + 1] << 8));
                    srcPos += 2;
                    pixels[dstOff + x] = Bgr555ToRgba(c, fmt.Color0TransparentFor16bpp);
                }
            }
        }
        else if (fmt.PixelMode == PsxPixelMode.Bpp8)
        {
            for (int y = 0; y < h; y++)
            {
                int dstOff = y * widthPixels;
                for (int x = 0; x < widthPixels; x++)
                {
                    byte idx = raw[srcPos++];
                    if (index0Transparent && idx == 0)
                        pixels[dstOff + x] = Transparent;
                    else
                        pixels[dstOff + x] = pal![idx];
                }
            }
        }
        else // 4bpp
        {
            int rowBytes = wWords * 2;
            for (int y = 0; y < h; y++)
            {
                int dstOff = y * widthPixels;
                int x = 0;
                for (int bx = 0; bx < rowBytes; bx++)
                {
                    byte b = raw[srcPos++];
                    int i0 = b & 0x0F;
                    int i1 = (b >> 4) & 0x0F;

                    pixels[dstOff + x] = (index0Transparent && i0 == 0) ? Transparent : pal![i0];
                    pixels[dstOff + x + 1] = (index0Transparent && i1 == 0) ? Transparent : pal![i1];
                    x += 2;
                }
            }
        }

        byte[] rgba = new byte[pixels.Length * 4];
        for (int i = 0; i < pixels.Length; i++)
        {
            uint p = pixels[i];
            rgba[i * 4 + 0] = (byte)p;
            rgba[i * 4 + 1] = (byte)(p >> 8);
            rgba[i * 4 + 2] = (byte)(p >> 16);
            rgba[i * 4 + 3] = (byte)(p >> 24);
        }

        return new RgbaImage(widthPixels, h, rgba);
    }
}
