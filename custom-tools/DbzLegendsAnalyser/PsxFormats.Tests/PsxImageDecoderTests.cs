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

        TitleBAtlas? atlas = TitleBLoader.DecodeAtlas(file, TitleBLoader.ReadLoadEntries(file), imageEntry, clutEntry);

        Assert.NotNull(atlas);
        Assert.Equal(width, atlas.Image.Width);
        Assert.Equal(height, atlas.Image.Height);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(atlas.Image.Rgba)));
    }
}
