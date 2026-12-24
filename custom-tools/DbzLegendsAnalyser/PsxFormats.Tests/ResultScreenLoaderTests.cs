using System.Buffers.Binary;
using System.Security.Cryptography;
using PsxTools;
using Xunit;

namespace PsxFormats.Tests;

public class ResultScreenLoaderTests
{
    private const string Name = "VSEXT.B";

    private static byte[] ReadFile() => File.ReadAllBytes(GameData.File(Path.Combine("SUB", Name)));

    // SHA-256 of the RGBA bytes given by a separate Python decoder, whose pictures were compared with a capture of the game.
    [Fact]
    public void The_background_and_the_letters_are_decoded()
    {
        ResultScreenPictures pictures = ResultScreenLoader.Load(ReadFile(), Name);

        Assert.Equal((320, 240), (pictures.Background.Width, pictures.Background.Height));
        Assert.Equal((256, 96), (pictures.Letters.Width, pictures.Letters.Height));
        Assert.Equal("0986AC39050DCF47012A80A23BBCD3A37336BC8CCE6B80DB25B28CE6DFE26A77", Convert.ToHexString(SHA256.HashData(pictures.Background.Rgba)));
        Assert.Equal("E1EC1037DE81365D1C4C7EE23CC50FFD8DD7E68992B5809E2E50D41166D36E6A", Convert.ToHexString(SHA256.HashData(pictures.Letters.Rgba)));
    }

    [Fact]
    public void Each_word_has_its_part_of_the_letters_and_its_place()
    {
        ResultScreenPictures pictures = ResultScreenLoader.Load(ReadFile(), Name);

        Assert.Equal((0, 0, 72, 48, 134, 72), Values(pictures.Player1));
        Assert.Equal((72, 0, 72, 48, 134, 72), Values(pictures.Player2));
        Assert.Equal((144, 0, 96, 48, 112, 72), Values(pictures.Com));
        Assert.Equal((0, 48, 128, 48, 96, 120), Values(pictures.Win));
    }

    // In the header, in the tables, in the raw picture and in the compressed one.
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(0x70)]
    [InlineData(0x110)]
    [InlineData(0x1000)]
    [InlineData(0x11C0)]
    public void A_truncated_file_is_refused_with_its_name(int length)
        => Assert.Contains(Name, Assert.Throws<InvalidDataException>(() => ResultScreenLoader.Load(ReadFile()[..length], Name)).Message);

    // The groups start with their part count; the texture page is 10 bytes further.
    [Theory]
    [InlineData(0xAC, 2)]
    [InlineData(0xAC + 10, 9)]
    [InlineData(0xF4 + 4, 200)]
    [InlineData(0x10C + 20, 0xFF00)]
    public void A_word_outside_the_letters_is_refused(int offset, int value)
    {
        byte[] file = ReadFile();
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(offset), (ushort)value);

        Assert.Contains("sprite group", Assert.Throws<InvalidDataException>(() => ResultScreenLoader.Load(file, Name)).Message);
    }

    private static (int, int, int, int, int, int) Values(SpriteGroupPart group)
        => (group.U, group.V, group.Width, group.Height, group.LocalX, group.LocalY);
}
