using System.Buffers.Binary;

namespace PsxTools;

/// <summary>One entry of the USAGI.B load table of SELECT.EXE: where the LZSS data starts in the file, and the VRAM
/// rectangle it is uploaded to (x and width in 16-bit words). 12 bytes: a u32 and four u16.</summary>
public readonly record struct UsagiBLoadEntry(int DataOffset, int VramX, int VramY, int WidthWords, int Height)
{
    public bool HasUploadRect => WidthWords > 0 && Height > 0;
    public int ByteCount => checked(WidthWords * Height * 2);
}

/// <summary>
/// Reads SUB\USAGI.B, the images of the SELECT.EXE menus. The file is a sequence of LZSS blocks with no header: the
/// table that describes them is in SELECT.EXE. Shared by the USAGI.B viewer and the CasaEngine converter, so the
/// format has one reader. Moved from DbzLegendsAnalyser/Viewers/USAGI_B_View.cs.
/// </summary>
public static class UsagiBLoader
{
    /// <summary>The load table, read by LoadUSAGI_B @ 0x80030908.</summary>
    public const uint LoadTableAddress = 0x8004F380;

    /// <summary>The first 18 entries are uploaded to VRAM; the last one has an empty rectangle and stays in RAM.</summary>
    public const int LoadEntryCount = 19;

    private const int LoadEntrySize = 12;
    private const int VramWidthWords = 1024;
    private const int VramHeight = 512;

    /// <exception cref="InvalidDataException">The table is outside the executable, or its content is not a load
    /// table: offsets that do not start at 0 and increase, or a rectangle outside VRAM.</exception>
    public static IReadOnlyList<UsagiBLoadEntry> ReadLoadTable(PsxExeFile selectExe)
    {
        ReadOnlySpan<byte> table = selectExe.Read(LoadTableAddress, LoadEntryCount * LoadEntrySize);
        var entries = new UsagiBLoadEntry[LoadEntryCount];
        for (int i = 0; i < entries.Length; i++)
        {
            ReadOnlySpan<byte> bytes = table.Slice(i * LoadEntrySize, LoadEntrySize);
            var entry = new UsagiBLoadEntry(
                BinaryPrimitives.ReadInt32LittleEndian(bytes),
                BinaryPrimitives.ReadUInt16LittleEndian(bytes[4..]),
                BinaryPrimitives.ReadUInt16LittleEndian(bytes[6..]),
                BinaryPrimitives.ReadUInt16LittleEndian(bytes[8..]),
                BinaryPrimitives.ReadUInt16LittleEndian(bytes[10..]));

            bool offsetIsValid = i == 0 ? entry.DataOffset == 0 : entry.DataOffset > entries[i - 1].DataOffset;
            bool rectIsValid = entry.VramX + entry.WidthWords <= VramWidthWords && entry.VramY + entry.Height <= VramHeight;
            if (!offsetIsValid || !rectIsValid || entry.HasUploadRect != (i < LoadEntryCount - 1))
                throw new InvalidDataException(
                    $"No USAGI.B load table at 0x{LoadTableAddress:X8} of the executable: entry {i} is {entry}.");

            entries[i] = entry;
        }

        return entries;
    }

    /// <summary>Decompresses every entry.</summary>
    /// <exception cref="InvalidDataException">An entry is outside the file, does not decompress, or is smaller than
    /// its VRAM rectangle.</exception>
    public static UsagiBImages Load(byte[] file, IReadOnlyList<UsagiBLoadEntry> entries)
    {
        var data = new byte[entries.Count][];
        for (int i = 0; i < data.Length; i++)
        {
            int start = entries[i].DataOffset;
            int end = i + 1 < entries.Count ? entries[i + 1].DataOffset : file.Length;
            if (start < 0 || end <= start || end > file.Length)
                throw new InvalidDataException($"USAGI.B entry {i} (0x{start:X}..0x{end:X}) is out of range.");

            data[i] = LzssDecompressor.Decompress(file[start..end]);
            if (data[i].Length < entries[i].ByteCount)
                throw new InvalidDataException(
                    $"USAGI.B entry {i} holds {data[i].Length} bytes, its VRAM rectangle needs {entries[i].ByteCount}.");
        }

        return new UsagiBImages(entries, data);
    }
}

/// <summary>The decompressed entries of USAGI.B, addressed as the game does: by VRAM position.</summary>
public sealed class UsagiBImages
{
    /// <summary>The two entries that hold colour tables; the others hold pixels.</summary>
    public static readonly IReadOnlyList<int> ClutEntryIndices = new[] { 15, 16 };

    private readonly IReadOnlyList<byte[]> _data;

    internal UsagiBImages(IReadOnlyList<UsagiBLoadEntry> entries, IReadOnlyList<byte[]> data)
    {
        Entries = entries;
        _data = data;
    }

    public IReadOnlyList<UsagiBLoadEntry> Entries { get; }

    public ReadOnlySpan<byte> GetData(int entryIndex) => _data[entryIndex];

    /// <summary>The colour table at a VRAM position, as a CLUT of one palette: 16 colours in 4bpp, 256 in 8bpp.</summary>
    /// <exception cref="InvalidDataException">No colour table entry covers the position.</exception>
    public PsxImageDecoder.PsxClut GetClut(PsxImageDecoder.PsxPixelMode pixelMode, int clutX, int clutY)
    {
        int colorCount = pixelMode switch
        {
            PsxImageDecoder.PsxPixelMode.Bpp4 => 16,
            PsxImageDecoder.PsxPixelMode.Bpp8 => 256,
            _ => throw new ArgumentOutOfRangeException(nameof(pixelMode), pixelMode, "A CLUT needs an indexed mode."),
        };

        foreach (int entryIndex in ClutEntryIndices)
        {
            UsagiBLoadEntry entry = Entries[entryIndex];
            int column = clutX - entry.VramX;
            int row = clutY - entry.VramY;
            if (column < 0 || column + colorCount > entry.WidthWords || row < 0 || row >= entry.Height)
                continue;

            int offset = (row * entry.WidthWords + column) * 2;
            return new PsxImageDecoder.PsxClut(
                BinaryReaderHelper.ReadUShortArrayFast(_data[entryIndex], offset, colorCount), colorCount);
        }

        throw new InvalidDataException($"USAGI.B has no {colorCount}-colour CLUT at ({clutX}, {clutY}).");
    }

    /// <summary>Decodes one whole entry with the colour table at a VRAM position.</summary>
    public PsxImageDecoder.RgbaImage DecodeEntry(int entryIndex, PsxImageDecoder.PsxImageFormat format, int clutX, int clutY)
    {
        UsagiBLoadEntry entry = Entries[entryIndex];
        return PsxImageDecoder.DecodeToRgba(
            _data[entryIndex],
            new PsxImageDecoder.PsxImageLayout(entry.WidthWords, entry.Height),
            format,
            GetClut(format.PixelMode, clutX, clutY));
    }

    /// <summary>
    /// Decodes what a sprite shows: the rectangle at (u, v) of a texture page. The rectangle may span several entries;
    /// a pixel no entry covers stays transparent.
    /// </summary>
    /// <param name="tpage">The PSX texture page number: bits 0-3 are x / 64 words, bit 4 is y / 256.</param>
    /// <exception cref="InvalidDataException">The rectangle is empty or overlaps no pixel entry.</exception>
    public PsxImageDecoder.RgbaImage DecodeSprite(
        PsxImageDecoder.PsxImageFormat format, int tpage, int u, int v, int width, int height, int clutX, int clutY)
    {
        if (width <= 0 || height <= 0)
            throw new InvalidDataException($"Requested USAGI.B crop has invalid size {width}x{height}.");

        int pixelsPerWord = format.PixelMode == PsxImageDecoder.PsxPixelMode.Bpp4 ? 4 : 2;
        int sourceX = (tpage & 0x0F) * 64 * pixelsPerWord + u;
        int sourceY = ((tpage >> 4) & 1) * 256 + v;

        byte[] rgba = new byte[width * height * 4];
        bool copied = false;
        for (int i = 0; i < Entries.Count; i++)
        {
            UsagiBLoadEntry entry = Entries[i];
            if (ClutEntryIndices.Contains(i) || !entry.HasUploadRect)
                continue;

            int entryX = entry.VramX * pixelsPerWord;
            int left = Math.Max(sourceX, entryX);
            int right = Math.Min(sourceX + width, entryX + entry.WidthWords * pixelsPerWord);
            int top = Math.Max(sourceY, entry.VramY);
            int bottom = Math.Min(sourceY + height, entry.VramY + entry.Height);
            if (left >= right || top >= bottom)
                continue;

            PsxImageDecoder.RgbaImage image = DecodeEntry(i, format, clutX, clutY);
            for (int y = top; y < bottom; y++)
            {
                Array.Copy(
                    image.Rgba, ((y - entry.VramY) * image.Width + left - entryX) * 4,
                    rgba, ((y - sourceY) * width + left - sourceX) * 4,
                    (right - left) * 4);
            }

            copied = true;
        }

        if (!copied)
            throw new InvalidDataException(
                $"Requested USAGI.B crop tpage 0x{tpage:X2} ({u}, {v}) {width}x{height} overlaps no entry.");

        return new PsxImageDecoder.RgbaImage(width, height, rgba);
    }
}
