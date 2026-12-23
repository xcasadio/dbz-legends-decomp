using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class FaceLoaderTests
{
    private const string Name = "FACE.B";

    // SHA-256 of the RGBA bytes given by a separate Python decoder, whose pictures were checked by eye.
    [Theory]
    [InlineData(1, FaceDrawing.Normal, "6C81B34D20846E9C6C87523FAD50EBBA03287510FD00C9E821BB939CCD15E32C")]
    [InlineData(1, FaceDrawing.Hurt, "C16634AF76AAB58D7AE6E241D7869B0AEB9B4915DCE7276E5F52128A49C10A97")]
    [InlineData(1, FaceDrawing.Attacking, "EC1D977970C4A2F1BE85A6FC9E955CBE7F675651CD45CE60CD48B20678E9DA33")]
    [InlineData(38, FaceDrawing.Attacking, "4C17C48E570B593123D64DBAEBABEFDA35FE5C6C64A7CBFA442E002E25D39E12")]
    public void The_drawings_of_a_head_are_decoded(int character, FaceDrawing drawing, string sha256)
    {
        PsxImageDecoder.RgbaImage image = FaceLoader.Decode(ReadFile(), character, drawing, Name);

        Assert.Equal((FaceLoader.Size, FaceLoader.Size), (image.Width, image.Height));
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(image.Rgba)));
    }

    [Fact]
    public void The_114_drawings_are_those_of_the_separate_decoder()
    {
        byte[] file = ReadFile();
        byte[] all = Enumerable.Range(1, FaceLoader.FaceCount)
            .SelectMany(character => Enum.GetValues<FaceDrawing>().SelectMany(drawing => FaceLoader.Decode(file, character, drawing, Name).Rgba))
            .ToArray();

        Assert.Equal(114 * 48 * 48 * 4, all.Length);
        Assert.Equal("169241362783D602A8DD78E73964C77CDA9ECF740B3C189F7D1D668F50ADCDC7", Convert.ToHexString(SHA256.HashData(all)));
    }

    [Fact]
    public void Each_drawing_of_a_made_file_has_the_palette_of_its_head()
    {
        var file = new byte[38 * 0x1000];
        // The head 2: colour 1 is red, and the first pixel of the third drawing uses it.
        file[0x1000 + 2] = 0x1F;
        file[0x1000 + 0x920] = 0x01;

        Assert.Equal([255, 0, 0, 255], FaceLoader.Decode(file, 2, FaceDrawing.Attacking, Name).Rgba[..4]);
        Assert.All(FaceLoader.Decode(file, 1, FaceDrawing.Attacking, Name).Rgba, value => Assert.Equal(0, value));
        Assert.All(FaceLoader.Decode(file, 2, FaceDrawing.Hurt, Name).Rgba, value => Assert.Equal(0, value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(38 * 0x1000 - 1)]
    [InlineData(39 * 0x1000)]
    public void Another_size_is_refused_with_both_sizes(int length)
    {
        var exception = Assert.Throws<InvalidDataException>(() => FaceLoader.Decode(new byte[length], 1, FaceDrawing.Normal, Name));

        Assert.Contains($"'{Name}' has {length} bytes, expected 155648", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(39)]
    public void An_unknown_character_is_refused(int character)
        => Assert.Throws<ArgumentOutOfRangeException>(() => FaceLoader.Decode(new byte[38 * 0x1000], character, FaceDrawing.Normal, Name));

    private static byte[] ReadFile() => File.ReadAllBytes(GameData.File(Path.Combine("CHR_DATA", Name)));
}
