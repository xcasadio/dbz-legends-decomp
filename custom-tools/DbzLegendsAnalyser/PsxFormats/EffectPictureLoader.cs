namespace PsxTools;

/// <summary>
/// Reads the first picture of CHR_DATA\EFF_AUTO.B, 256x256 at 4 bits per pixel, LZSS-compressed. main (VS.EXE @ 0x80062134)
/// decompresses it from this position to (640, 0) in video memory.
/// </summary>
public static class EffectPictureLoader
{
    public const int Size = 256;

    /// <summary>The page at (640, 0), 4 bits per pixel, translucency at 50 %.</summary>
    public const int TexturePage = 0xA;

    private const int Position = 0xA0;

    /// <summary>The colour numbers, one byte per pixel, rows top to bottom: each user has its own colours.</summary>
    /// <exception cref="InvalidDataException">The picture cannot be read; the message names <paramref name="fileName"/>.</exception>
    public static byte[] ReadColorNumbers(byte[] file, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Length <= Position)
            throw new InvalidDataException($"'{fileName}': too short for a picture at 0x{Position:X}.");

        byte[] packed;
        try
        {
            packed = LzssDecompressor.Decompress(file[Position..]);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"'{fileName}': picture at 0x{Position:X}: {exception.Message}", exception);
        }

        if (packed.Length * 2 != Size * Size)
            throw new InvalidDataException($"'{fileName}': the picture at 0x{Position:X} has {packed.Length * 2} pixels, expected {Size * Size}.");

        var numbers = new byte[Size * Size];
        for (int i = 0; i < packed.Length; i++)
        {
            numbers[i * 2] = (byte)(packed[i] & 0x0F);
            numbers[i * 2 + 1] = (byte)(packed[i] >> 4);
        }

        return numbers;
    }
}
