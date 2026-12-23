using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class BattleHudImageLoaderTests
{
    private const string Name = "OV_CHR_A.B";

    // SHA-256 of the RGBA bytes of all the palettes, given by a separate Python decoder, whose pictures were checked by eye.
    [Theory]
    [InlineData(BattleHudPicture.Panels, 128, 128, 8, "9603A6DAF0A94999A11AA9F5BFB9FE98335B3E4403E8B558EDF4F582391ACB4F")]
    [InlineData(BattleHudPicture.Unused, 160, 112, 8, "57A164B6A9D59BEF9B8F3954E5D4C126B33DECD4A0ECD52FBF215A593C2611E5")]
    [InlineData(BattleHudPicture.Gauge, 80, 96, 1, "CF711AFB5F2B01E376BCFD8FF7B86B570049775C339A8FB0AD620A7AE2217A12")]
    [InlineData(BattleHudPicture.Digits, 256, 32, 8, "0E00CBCD7D08C44F8DE5F2FE042CE426D82FCEDBB429A1C786FB81320F1AF0FD")]
    public void Each_picture_is_decoded_with_its_palettes(BattleHudPicture picture, int width, int height, int palettes, string sha256)
    {
        BattleHudImages images = BattleHudImageLoader.Read(ReadFile(), Name);

        Assert.Equal(palettes, BattleHudImages.PaletteCount(picture));
        PsxImageDecoder.RgbaImage[] decoded = Enumerable.Range(0, palettes).Select(palette => images.Decode(picture, palette)).ToArray();
        Assert.All(decoded, image => Assert.Equal((width, height), (image.Width, image.Height)));
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(decoded.SelectMany(image => image.Rgba).ToArray())));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1000)]
    public void A_truncated_file_is_refused_with_its_name(int length)
    {
        var exception = Assert.Throws<InvalidDataException>(() => BattleHudImageLoader.Read(ReadFile()[..length], Name));

        Assert.Contains($"'{Name}'", exception.Message);
    }

    [Fact]
    public void Another_decompressed_size_is_refused_with_both_sizes()
    {
        // One command: a literal byte.
        var exception = Assert.Throws<InvalidDataException>(() => BattleHudImageLoader.Read([1, 0, 0, 0x55], Name));

        Assert.Contains($"'{Name}' has 1 bytes once decompressed, expected 29696", exception.Message);
    }

    private static byte[] ReadFile() => File.ReadAllBytes(GameData.File(Path.Combine("CHR_DATA", Name)));
}
