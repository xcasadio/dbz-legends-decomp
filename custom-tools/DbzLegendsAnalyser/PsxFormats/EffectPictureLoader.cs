using System.Buffers.Binary;

namespace PsxTools;

/// <summary>
/// Reads the pictures of CHR_DATA\EFF_AUTO.B: five palettes of 16 colours, then two pictures of 256x256 at 4 bits per pixel,
/// LZSS-compressed. main (VS.EXE @ 0x80062134) decompresses the first one to (640, 0) in video memory.
/// </summary>
public static class EffectPictureLoader
{
    public const int Size = 256;

    /// <summary>The page at (640, 0), 4 bits per pixel, translucency at 50 %.</summary>
    public const int TexturePage = 0xA;

    /// <summary>The page of the second picture, at (640, 256).</summary>
    public const int SecondTexturePage = 0x1A;

    public const int PaletteCount = 5, ColorCount = 16;

    private const int Position = 0xA0, SecondPosition = 0x355C;

    /// <summary>The colour numbers of the first picture, one byte per pixel, rows top to bottom: each user has its own
    /// colours.</summary>
    /// <exception cref="InvalidDataException">The picture cannot be read; the message names <paramref name="fileName"/>.</exception>
    public static byte[] ReadColorNumbers(byte[] file, string fileName) => ReadColorNumbers(file, fileName, Position);

    /// <summary>Both pictures and the palettes of the effects.</summary>
    /// <exception cref="InvalidDataException">A picture cannot be read; the message names <paramref name="fileName"/>.</exception>
    public static EffectPictures Read(byte[] file, string fileName)
    {
        byte[] first = ReadColorNumbers(file, fileName, Position);
        byte[] second = ReadColorNumbers(file, fileName, SecondPosition);
        var colors = new ushort[PaletteCount * ColorCount];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(i * sizeof(ushort)));

        return new EffectPictures(first, second, new PsxImageDecoder.PsxClut(colors, ColorCount));
    }

    private static byte[] ReadColorNumbers(byte[] file, string fileName, int position)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Length <= position)
            throw new InvalidDataException($"'{fileName}': too short for a picture at 0x{position:X}.");

        byte[] packed;
        try
        {
            packed = LzssDecompressor.Decompress(file[position..]);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"'{fileName}': picture at 0x{position:X}: {exception.Message}", exception);
        }

        if (packed.Length * 2 != Size * Size)
            throw new InvalidDataException($"'{fileName}': the picture at 0x{position:X} has {packed.Length * 2} pixels, expected {Size * Size}.");

        return PsxImageDecoder.UnpackColorNumbers(packed);
    }
}

/// <summary>The two pictures of the effects, as colour numbers, one byte per pixel, and their palettes.</summary>
public sealed record EffectPictures(byte[] First, byte[] Second, PsxImageDecoder.PsxClut Palettes);
