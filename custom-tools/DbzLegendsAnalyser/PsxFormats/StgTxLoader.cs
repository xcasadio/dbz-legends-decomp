using System.Buffers.Binary;

namespace PsxTools;

/// <summary>One image or CLUT of an STGxTX.B file: seven little-endian words (docs/STG_TX_FILE_FORMAT.md).</summary>
/// <param name="Kind">0 = LZSS-compressed, 1 = raw.</param>
/// <param name="DataOffset">Start of the data, from the start of the file.</param>
public readonly record struct StgTxRecord(
    uint Kind,
    uint DataOffset,
    uint VramX,
    uint VramY,
    uint WidthWords,
    uint Height,
    uint IsClutFlag)
{
    public bool IsCompressed => Kind == 0;
    public bool IsClut => IsClutFlag != 0;
    public long ByteCount => (long)WidthWords * Height * 2;
}

/// <summary>
/// Reads the battle arena images STG\STG1TX.B to STG8TX.B, with the layout of the game's own loader
/// (VS.EXE @ 0x80061BD8): a record count, then the records, whose data offsets count from the start of the file.
/// </summary>
public static class StgTxLoader
{
    private const int RecordSize = 7 * sizeof(uint);

    /// <summary>Texels of one side of the ground picture in the file.</summary>
    public const int GroundSize = 64;

    /// <summary>Texels of one side of a backdrop view in the file; the file stacks <see cref="BackdropViewCount"/> of them.</summary>
    public const int BackdropViewSize = 128;

    public const int BackdropViewCount = 2;

    // Where the game's drawing code reads them: tpage 0xB and CLUT 0x7880 (0x80041638), tpage 0x8F and CLUT 0x7900 (0x80041BEC).
    private static readonly (uint X, uint Y) GroundImage = (704, 0), GroundClut = (0, 482);
    private static readonly (uint X, uint Y) BackdropImage = (960, 0), BackdropClut = (0, 484);

    /// <exception cref="InvalidDataException">The table or a record does not fit the file, or a kind is unknown; the
    /// message names <paramref name="fileName"/> and the record.</exception>
    public static IReadOnlyList<StgTxRecord> ReadRecords(byte[] file, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Length < sizeof(uint))
            throw new InvalidDataException($"'{fileName}': too short for a record count.");

        uint count = BinaryPrimitives.ReadUInt32LittleEndian(file);
        if (count == 0 || sizeof(uint) + (long)count * RecordSize > file.Length)
            throw new InvalidDataException($"'{fileName}': a table of {count} records does not fit in {file.Length} bytes.");

        var records = new StgTxRecord[count];
        for (int i = 0; i < records.Length; i++)
        {
            int start = sizeof(uint) + i * RecordSize;
            uint Word(int index) => BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(start + index * sizeof(uint)));
            var record = new StgTxRecord(Word(0), Word(1), Word(2), Word(3), Word(4), Word(5), Word(6));

            if (record.Kind > 1)
                throw new InvalidDataException($"'{fileName}': record {i} has the unknown kind {record.Kind}.");
            long dataEnd = record.DataOffset + (record.IsCompressed ? 1 : record.ByteCount);
            if (dataEnd > file.Length)
                throw new InvalidDataException($"'{fileName}': record {i} has its data at 0x{record.DataOffset:X}, outside the file (0x{file.Length:X} bytes).");

            records[i] = record;
        }

        return records;
    }

    /// <summary>The ground picture, 64x64.</summary>
    /// <exception cref="InvalidDataException">A needed record is missing or has another size.</exception>
    public static PsxImageDecoder.RgbaImage DecodeGround(byte[] file, IReadOnlyList<StgTxRecord> records, string fileName)
        => Decode(file, records, fileName, GroundImage, GroundClut, PsxImageDecoder.PsxPixelMode.Bpp4, GroundSize, GroundSize);

    /// <summary>The two backdrop views, one above the other, 128x256.</summary>
    /// <exception cref="InvalidDataException">A needed record is missing or has another size.</exception>
    public static PsxImageDecoder.RgbaImage DecodeBackdrop(byte[] file, IReadOnlyList<StgTxRecord> records, string fileName)
        => Decode(file, records, fileName, BackdropImage, BackdropClut, PsxImageDecoder.PsxPixelMode.Bpp8,
            BackdropViewSize, BackdropViewSize * BackdropViewCount);

    private static PsxImageDecoder.RgbaImage Decode(
        byte[] file, IReadOnlyList<StgTxRecord> records, string fileName, (uint X, uint Y) imageAt, (uint X, uint Y) clutAt,
        PsxImageDecoder.PsxPixelMode mode, int width, int height)
    {
        bool is4Bpp = mode == PsxImageDecoder.PsxPixelMode.Bpp4;
        int widthWords = width / (is4Bpp ? 4 : 2);
        int colors = is4Bpp ? 16 : 256;
        byte[] image = ReadData(file, records, fileName, imageAt, widthWords, height);
        byte[] clut = ReadData(file, records, fileName, clutAt, colors, 1);

        return PsxImageDecoder.DecodeToRgba(
            image,
            new PsxImageDecoder.PsxImageLayout(widthWords, height),
            new PsxImageDecoder.PsxImageFormat(mode, HardwareTransparency: true),
            new PsxImageDecoder.PsxClut(BinaryReaderHelper.ReadUShortArrayFast(clut, 0, colors), colors));
    }

    private static byte[] ReadData(
        byte[] file, IReadOnlyList<StgTxRecord> records, string fileName, (uint X, uint Y) at, int widthWords, int height)
    {
        for (int i = 0; i < records.Count; i++)
        {
            StgTxRecord record = records[i];
            if (record.VramX != at.X || record.VramY != at.Y)
                continue;

            if (record.WidthWords != widthWords || record.Height != height)
                throw new InvalidDataException(
                    $"'{fileName}': record {i} at ({at.X}, {at.Y}) is {record.WidthWords}x{record.Height} words, expected {widthWords}x{height}.");

            byte[] data;
            try
            {
                data = record.IsCompressed
                    ? LzssDecompressor.Decompress(file[(int)record.DataOffset..])
                    : file.AsSpan((int)record.DataOffset, (int)record.ByteCount).ToArray();
            }
            catch (InvalidDataException exception)
            {
                throw new InvalidDataException($"'{fileName}': record {i} at ({at.X}, {at.Y}): {exception.Message}", exception);
            }

            if (data.Length != record.ByteCount)
                throw new InvalidDataException($"'{fileName}': record {i} at ({at.X}, {at.Y}) gives {data.Length} bytes, expected {record.ByteCount}.");
            return data;
        }

        throw new InvalidDataException($"'{fileName}': no record at ({at.X}, {at.Y}).");
    }
}
