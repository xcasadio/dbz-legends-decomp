namespace PsxTools;

/// <summary>The three drawings of the head of a fighter in the panels of a battle (0x80055F94, 0x80058120).</summary>
public enum FaceDrawing
{
    Normal,
    Hurt,
    Attacking,
}

/// <summary>
/// Reads CHR_DATA\FACE.B as the start of a battle does (VS.EXE @ 0x8005CBE0): the block n - 1 is the head of the character n.
/// </summary>
public static class FaceLoader
{
    public const int FaceCount = 38;
    public const int DrawingCount = 3;

    /// <summary>The width and the height of a drawing.</summary>
    public const int Size = 48;

    // One block: a palette, then the drawings one after the other.
    private const int BlockSize = 0x1000, PaletteColors = 16, FirstDrawing = 0x20, DrawingSize = Size * Size / 2;

    /// <param name="fileName">Named in the error message.</param>
    /// <exception cref="InvalidDataException">The file does not have the size of 38 heads.</exception>
    public static void Check(byte[] file, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Length != FaceCount * BlockSize)
            throw new InvalidDataException($"'{fileName}' has {file.Length} bytes, expected {FaceCount * BlockSize}: {FaceCount} heads of {BlockSize}.");
    }

    /// <param name="character">The number of the character, from 1.</param>
    /// <param name="fileName">Named in the error message.</param>
    /// <exception cref="InvalidDataException">The file does not have the size of 38 heads.</exception>
    public static PsxImageDecoder.RgbaImage Decode(byte[] file, int character, FaceDrawing drawing, string fileName)
    {
        Check(file, fileName);
        ArgumentOutOfRangeException.ThrowIfLessThan(character, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(character, FaceCount);
        if (!Enum.IsDefined(drawing))
            throw new ArgumentOutOfRangeException(nameof(drawing));

        int block = (character - 1) * BlockSize;
        return PsxImageDecoder.DecodeToRgba(
            file.AsSpan(block + FirstDrawing + (int)drawing * DrawingSize, DrawingSize),
            new PsxImageDecoder.PsxImageLayout(Size / 4, Size),
            new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp4, HardwareTransparency: true),
            new PsxImageDecoder.PsxClut(BinaryReaderHelper.ReadUShortArrayFast(file, block, PaletteColors), PaletteColors));
    }
}
