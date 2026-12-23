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

    [Fact]
    public void Both_pictures_and_the_five_palettes_are_read()
    {
        byte[] file = MadeUpFile();

        EffectPictures pictures = EffectPictureLoader.Read(file, Name);

        Assert.Equal(Enumerable.Range(0, 256 * 256).Select(i => (byte)(i % 2 == 0 ? 1 : 2)), pictures.First);
        Assert.Equal(Enumerable.Range(0, 256 * 256).Select(i => (byte)(i % 2 == 0 ? 3 : 4)), pictures.Second);
        Assert.Equal(pictures.First, EffectPictureLoader.ReadColorNumbers(file, Name));
        Assert.Equal(5, pictures.Palettes.PaletteCount);
        Assert.Equal(0x0100 + 16 * 4 + 3, pictures.Palettes.GetPalette(4)[3]);
    }

    [Fact]
    public void A_file_without_its_second_picture_is_refused()
    {
        var exception = Assert.Throws<InvalidDataException>(() => EffectPictureLoader.Read(MadeUpFile()[..0x3000], Name));

        Assert.Contains("'EFF_AUTO.B': too short for a picture at 0x355C", exception.Message);
    }

    /// <summary>Palettes whose colours are numbered from 0x100, then two pictures of one repeated byte.</summary>
    private static byte[] MadeUpFile()
    {
        byte[] first = Repeat(0x21), second = Repeat(0x43);
        var file = new byte[0x355C + second.Length];
        for (int i = 0; i < 80; i++)
            BitConverter.TryWriteBytes(file.AsSpan(i * 2), (ushort)(0x100 + i));
        first.CopyTo(file, 0xA0);
        second.CopyTo(file, 0x355C);
        return file;
    }

    /// <summary>The compressed form of 32768 times the same byte: the byte, then copies of the one before.</summary>
    private static byte[] Repeat(byte value)
    {
        var lengths = new List<int>();
        for (int left = 256 * 128 - 1; left > 0; left -= lengths[^1])
            lengths.Add(Math.Min(left, 64));

        var bytes = new List<byte>(BitConverter.GetBytes((ushort)(lengths.Count + 1)));
        for (int command = 0; command <= lengths.Count; command++)
        {
            if (command % 8 == 0)
                bytes.Add((byte)(command == 0 ? 0x7F : 0xFF));
            if (command == 0)
                bytes.Add(value);
            else
                bytes.AddRange([(byte)(lengths[command - 1] - 1 << 2), 0]);
        }

        return [.. bytes];
    }
}
