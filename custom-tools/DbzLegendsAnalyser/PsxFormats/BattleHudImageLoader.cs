namespace PsxTools;

/// <summary>The pictures of CHR_DATA\OV_CHR_A.B.</summary>
public enum BattleHudPicture
{
    /// <summary>The panels, their bars, the letters and "PAUSE": 128 x 128, 8 palettes.</summary>
    Panels,

    /// <summary>A coloured frame that the display of a battle does not use: 160 x 112, 8 palettes.</summary>
    Unused,

    /// <summary>The two halves of the frame of the central gauge, then two strips that only number the colours of VS.EXE: 80 x 96.</summary>
    Gauge,

    /// <summary>The large digits: 256 x 32, 8 palettes.</summary>
    Digits,
}

/// <summary>Reads CHR_DATA\OV_CHR_A.B, the pictures of the display of a battle, as VS.EXE @ 0x8005CBE0 sends it to the video memory.</summary>
public static class BattleHudImageLoader
{
    /// <param name="fileName">Named in the error message.</param>
    /// <exception cref="InvalidDataException">The file cannot be decompressed or has another size.</exception>
    public static BattleHudImages Read(byte[] file, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);
        byte[] data;
        try
        {
            data = LzssDecompressor.Decompress(file);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"'{fileName}': {exception.Message}", exception);
        }

        if (data.Length != BattleHudImages.ByteCount)
            throw new InvalidDataException($"'{fileName}' has {data.Length} bytes once decompressed, expected {BattleHudImages.ByteCount}.");
        return new BattleHudImages(data);
    }
}

/// <summary>The decompressed pictures, decoded on demand with a transparent colour 0x0000, the rule of the console.</summary>
public sealed class BattleHudImages
{
    internal const int ByteCount = 0x7400;

    private const int SmallColors = 16, SmallPalettes = 8, LargeColors = 256;

    private readonly byte[] _data;
    private readonly PsxImageDecoder.PsxClut _small, _large;

    internal BattleHudImages(byte[] data)
    {
        _data = data;
        _small = new PsxImageDecoder.PsxClut(BinaryReaderHelper.ReadUShortArrayFast(data, 0, SmallColors * SmallPalettes), SmallColors);
        _large = new PsxImageDecoder.PsxClut(BinaryReaderHelper.ReadUShortArrayFast(data, 0x100, LargeColors), LargeColors);
    }

    public static int PaletteCount(BattleHudPicture picture) => picture == BattleHudPicture.Gauge ? 1 : SmallPalettes;

    public PsxImageDecoder.RgbaImage Decode(BattleHudPicture picture, int palette = 0)
    {
        (int offset, int widthWords, int height) = picture switch
        {
            BattleHudPicture.Panels => (0x300, 0x20, 0x80),
            BattleHudPicture.Unused => (0x2300, 0x28, 0x70),
            BattleHudPicture.Gauge => (0x4600, 0x28, 0x60),
            BattleHudPicture.Digits => (0x6400, 0x40, 0x20),
            _ => throw new ArgumentOutOfRangeException(nameof(picture)),
        };
        bool isLarge = picture == BattleHudPicture.Gauge;
        return PsxImageDecoder.DecodeToRgba(
            _data.AsSpan(offset, widthWords * height * sizeof(ushort)),
            new PsxImageDecoder.PsxImageLayout(widthWords, height),
            new PsxImageDecoder.PsxImageFormat(isLarge ? PsxImageDecoder.PsxPixelMode.Bpp8 : PsxImageDecoder.PsxPixelMode.Bpp4, HardwareTransparency: true),
            isLarge ? _large : _small,
            palette);
    }
}
