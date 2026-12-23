using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class EffectPictureLoaderTests
{
    private const string Name = "EFF_AUTO.B";

    private static byte[] ReadFile() => File.ReadAllBytes(GameData.File(Path.Combine("CHR_DATA", Name)));

    // The shadow of the fighters: 32x32 at (8, 168). SHA-256 of RGBA bytes given by a separate Python decoder, black at 50 %
    // where the colour number is not 0; the disc was checked by eye.
    [Fact]
    public void The_shadow_picture_is_the_disc_of_the_reference_decoder()
    {
        byte[] numbers = EffectPictureLoader.ReadColorNumbers(ReadFile(), Name);
        var rgba = new byte[32 * 32 * 4];
        for (int i = 0; i < 32 * 32; i++)
            rgba[i * 4 + 3] = (byte)(numbers[(168 + i / 32) * EffectPictureLoader.Size + 8 + i % 32] == 0 ? 0 : 128);

        Assert.Equal("C4ED30294507E26D02BA91681567B42CC19650F686B5C149638605B1D6A83A49", Convert.ToHexString(SHA256.HashData(rgba)));
    }

    [Theory]
    [InlineData(0x80)]
    [InlineData(0x200)]
    public void A_truncated_file_is_refused_with_its_name(int length)
    {
        var exception = Assert.Throws<InvalidDataException>(() => EffectPictureLoader.ReadColorNumbers(ReadFile()[..length], Name));

        Assert.Contains("'EFF_AUTO.B'", exception.Message);
    }
}
