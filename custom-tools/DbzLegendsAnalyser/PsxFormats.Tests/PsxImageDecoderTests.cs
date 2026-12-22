using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class PsxImageDecoderTests
{
    // SHA-256 of the RGBA bytes the former PsxImageDecoder.DecodeToTexture2D produced for the
    // three TITLE.B atlases, read back with Texture2D.GetData before the decoder moved to
    // PsxFormats (2026-12-22, ADR-0001). Keyed by the image entry index of the load script.
    [Theory]
    [InlineData(0, 1, 320, 240, "86464589C07DEE1DBBEA9673DF5E72924533F12CDD619710FF131F116AFB410D")]
    [InlineData(2, 3, 256, 256, "0ECA9CF786B1014E5F1C63D82C2B55A5B8CD5E25F1E814F10470D7FB132EB659")]
    [InlineData(4, 5, 256, 128, "61D9A399B282847209C03C7341A4435058043AA793A8CA59E05CAF763ADDB2E1")]
    public void DecodeToRgba_matches_the_former_texture_decoder(int imageEntry, int clutEntry, int width, int height, string sha256)
    {
        byte[] file = File.ReadAllBytes(GameData.File(Path.Combine("SUB", "TITLE.B")));
        uint[] image = ReadEntry(file, imageEntry);
        uint[] clutWords = ReadEntry(file, clutEntry);

        int colorCount = checked((int)(clutWords[4] * clutWords[5]));
        ushort[] colors = BinaryReaderHelper.ReadUShortArrayFast(file, checked((int)clutWords[1]), colorCount);
        var clut = new PsxImageDecoder.PsxClut(colors, colorCount >= 256 ? 256 : 16);
        var mode = clut.ColorsPerPalette == 16 ? PsxImageDecoder.PsxPixelMode.Bpp4 : PsxImageDecoder.PsxPixelMode.Bpp8;

        int offset = checked((int)image[1]);
        byte[] data = image[0] == 0
            ? LzssDecompressor.Decompress(file[offset..])
            : file[offset..(offset + checked((int)(image[4] * image[5] * 2)))];

        PsxImageDecoder.RgbaImage rgba = PsxImageDecoder.DecodeToRgba(
            data,
            new PsxImageDecoder.PsxImageLayout((int)image[4], (int)image[5]),
            new PsxImageDecoder.PsxImageFormat(mode),
            clut);

        Assert.Equal(width, rgba.Width);
        Assert.Equal(height, rgba.Height);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(rgba.Rgba)));
    }

    // TITLE.B word 1 is the load-script offset; the script is a count then 28-byte entries
    // of seven words (docs/TITLE_B_FILE_FORMAT_ANALYSIS.md).
    private static uint[] ReadEntry(byte[] file, int index)
    {
        int script = checked((int)BitConverter.ToUInt32(file, 4));
        var words = new uint[7];
        for (int k = 0; k < 7; k++)
            words[k] = BitConverter.ToUInt32(file, script + 4 + index * 28 + k * 4);
        return words;
    }
}
