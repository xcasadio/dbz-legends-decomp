using System.Buffers.Binary;

namespace PsxTools;

/// <summary>One picture of a sequence: a group (its place and size), an image and a list of hit segments, by number.</summary>
public readonly record struct FighterFrame(int Group, int Image, int HitSegments);

/// <summary>Where a picture goes: its top-left corner counts from (128, 128), which is the ground point of the fighter.</summary>
public readonly record struct FighterSpriteGroup(int LocalX, int LocalY, int Width, int Height);

/// <summary>
/// Reads the fighter archives AT1\*.B and AT2\*.B as ActivateFighterInSlot (VS.EXE @ 0x80027340) and the sprite operations
/// of the animation streams (0x800554E8, 0x8005574C, 0x80055C6C) do: docs/AT_FILE_FORMAT.md.
/// </summary>
public static class FighterArchiveLoader
{
    /// <summary>The drawn views, from the back (0) to the front (4).</summary>
    public const int ViewCount = 5;

    /// <summary>The ground point of a fighter in the coordinates of a group (DrawSpriteGroup @ 0x80052DB4).</summary>
    public const int LocalOrigin = 128;

    /// <param name="file">The archive.</param>
    /// <param name="vsExe">VS.EXE: some entries are addresses in it.</param>
    /// <param name="fileName">Named in the error messages.</param>
    /// <exception cref="InvalidDataException">The archive is not consistent; the message names the file and the entry.</exception>
    public static FighterArchive Read(byte[] file, byte[] vsExe, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(vsExe);
        return new FighterArchive(file, vsExe, fileName);
    }
}

/// <summary>One fighter archive. Sequences and groups are checked when it is read; images are decoded on demand.</summary>
public sealed class FighterArchive
{
    private const int EntryCount = 16;
    private const int GroupsEntry = 5, DelaysEntry = 6, FirstSequencesEntry = 7, StreamsEntry = 14, PaletteEntry = 15;
    private const int ShownColors = 16;
    private const uint FirstAddress = 0x80000000;
    private const int ExeHeaderSize = 0x800;
    private const int NoScale = 0x1000;

    private readonly byte[] _file;
    private readonly byte[] _vsExe;
    private readonly string _fileName;
    private readonly uint _exeAddress;
    private readonly uint[] _entries = new uint[EntryCount];
    private readonly Dictionary<int, FighterSpriteGroup> _groups = new();
    private readonly PsxImageDecoder.PsxClut _palette;

    internal FighterArchive(byte[] file, byte[] vsExe, string fileName)
    {
        _file = file;
        _vsExe = vsExe;
        _fileName = fileName;
        if (vsExe.Length < ExeHeaderSize)
            throw new InvalidDataException($"'{fileName}': the executable it needs is too short.");
        _exeAddress = BinaryPrimitives.ReadUInt32LittleEndian(vsExe.AsSpan(0x18));

        uint table = ReadWord(0, "the entry table position");
        for (int i = 0; i < EntryCount; i++)
        {
            _entries[i] = ReadWord(table + (uint)i * sizeof(uint), $"the entry table, entry {i}");
            Bytes(_entries[i], sizeof(uint), Entry(i));
        }

        int count = CountSequences(table);
        var sequences = new IReadOnlyList<IReadOnlyList<FighterFrame>>[FighterArchiveLoader.ViewCount];
        for (int view = 0; view < sequences.Length; view++)
            sequences[view] = ReadSequences(view, count);
        Sequences = sequences;

        foreach (FighterFrame frame in sequences.SelectMany(view => view).SelectMany(sequence => sequence))
        {
            if (!_groups.ContainsKey(frame.Group))
                _groups.Add(frame.Group, ReadGroup(frame.Group));
        }

        // The colours 16 to 31 are the same ones, translucent, for the afterimages.
        ReadOnlySpan<byte> colors = Bytes(_entries[PaletteEntry], ShownColors * sizeof(ushort), Entry(PaletteEntry));
        _palette = new PsxImageDecoder.PsxClut(BinaryReaderHelper.ReadUShortArrayFast(colors.ToArray(), 0, ShownColors), ShownColors);
        FirstStreamAddress = ReadWord(_entries[StreamsEntry], Entry(StreamsEntry));
    }

    /// <summary>The frames, by view, then by sequence number.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<FighterFrame>>> Sequences { get; }

    /// <summary>The animation stream 0, which a fighter starts with: an address in VS.EXE, or a position in the file.</summary>
    public uint FirstStreamAddress { get; }

    /// <summary>The place and size of a group used by a sequence.</summary>
    public FighterSpriteGroup Group(int number) => _groups[number];

    /// <summary>The delay of a frame, in game steps: the frame stays for one step more.</summary>
    /// <param name="row">The row of the delay table; the animation stream chooses it with the sequence.</param>
    /// <exception cref="InvalidDataException">The row is outside the file.</exception>
    public int Delay(int row, int frame)
    {
        uint delays = ReadWord(_entries[DelaysEntry] + (uint)row * sizeof(uint), $"{Entry(DelaysEntry)}, row {row}");
        return Bytes(delays, frame + 1, $"{Entry(DelaysEntry)}, row {row}")[frame];
    }

    /// <summary>Decodes the image of a frame, as stored, with the size of its group.</summary>
    /// <exception cref="InvalidDataException">The image cannot be read, or its size is not the group's one.</exception>
    public PsxImageDecoder.RgbaImage DecodeImage(int view, FighterFrame frame)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)view, (uint)FighterArchiveLoader.ViewCount);
        FighterSpriteGroup group = Group(frame.Group);
        string what = $"{Entry(view)}, image {frame.Image}";
        uint position = ReadWord(_entries[view] + (uint)frame.Image * sizeof(uint), what);
        (byte[] source, int offset) = Locate(position, sizeof(ushort), what);

        byte[] pixels;
        try
        {
            pixels = LzssDecompressor.Decompress(source[offset..]);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"'{_fileName}': {what}: {exception.Message}", exception);
        }

        if (group.Width % 4 != 0 || pixels.Length * 2 != group.Width * group.Height)
            throw new InvalidDataException(
                $"'{_fileName}': {what} has {pixels.Length * 2} pixels, but its group {frame.Group} is {group.Width}x{group.Height}.");

        return PsxImageDecoder.DecodeToRgba(
            pixels,
            new PsxImageDecoder.PsxImageLayout(group.Width / 4, group.Height),
            new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp4, HardwareTransparency: true),
            _palette);
    }

    /// <summary>
    /// The file holds no sequence count. A sequence table ends where the next thing starts: another table or the first group.
    /// </summary>
    private int CountSequences(uint table)
    {
        var starts = new List<uint>(_entries) { table };
        for (uint group = _entries[GroupsEntry]; group < table; group += sizeof(uint))
            starts.Add(ReadWord(group, Entry(GroupsEntry)));

        int count = 0;
        foreach (int entry in Enumerable.Range(FirstSequencesEntry, FighterArchiveLoader.ViewCount))
        {
            uint start = _entries[entry];
            uint end = starts.Where(other => other > start).DefaultIfEmpty(start).Min();
            int size = end < FirstAddress ? (int)(end - start) : 0;
            int entries = size / sizeof(uint);
            if (entries == 0 || size % sizeof(uint) != 0 || (count != 0 && entries != count))
                throw new InvalidDataException($"'{_fileName}': {Entry(entry)} takes {size} bytes, not a table of {(count == 0 ? "sequences" : $"{count} sequences")}.");
            count = entries;
        }

        return count;
    }

    private IReadOnlyList<IReadOnlyList<FighterFrame>> ReadSequences(int view, int count)
    {
        int entry = FirstSequencesEntry + view;
        var sequences = new IReadOnlyList<FighterFrame>[count];
        for (int i = 0; i < count; i++)
        {
            string what = $"{Entry(entry)}, sequence {i}";
            uint position = ReadWord(_entries[entry] + (uint)i * sizeof(uint), what);
            var frames = new FighterFrame[Bytes(position, 1, what)[0]];
            ReadOnlySpan<byte> bytes = Bytes(position + 1, frames.Length * 3, what);
            for (int frame = 0; frame < frames.Length; frame++)
                frames[frame] = new FighterFrame(bytes[frame * 3], bytes[frame * 3 + 1], bytes[frame * 3 + 2]);
            sequences[i] = frames;
        }

        return sequences;
    }

    /// <summary>
    /// A part count, then one part: u, v, x and y, a CLUT, a texture page with the size code, the size when the code is 0,
    /// a rotation and a scale. Every group the sequences use has one part, not turned, at scale 1.
    /// </summary>
    private FighterSpriteGroup ReadGroup(int number)
    {
        string what = $"{Entry(GroupsEntry)}, group {number}";
        uint position = ReadWord(_entries[GroupsEntry] + (uint)number * sizeof(uint), what);
        ReadOnlySpan<byte> part = Bytes(position, 20, what);
        uint parts = BinaryPrimitives.ReadUInt32LittleEndian(part);

        int width = BinaryPrimitives.ReadUInt16LittleEndian(part[10..]) >> 9 & 0x78;
        int height = width;
        int transform = 12;
        if (width == 0)
        {
            width = BinaryPrimitives.ReadUInt16LittleEndian(part[12..]);
            height = BinaryPrimitives.ReadUInt16LittleEndian(part[14..]);
            transform = 16;
        }

        ReadOnlySpan<byte> values = Bytes(position + (uint)transform, 8, what);
        int rotation = BinaryPrimitives.ReadInt16LittleEndian(values);
        int scaleX = BinaryPrimitives.ReadInt16LittleEndian(values[4..]);
        int scaleY = BinaryPrimitives.ReadInt16LittleEndian(values[6..]);
        if (parts != 1 || rotation != 0 || scaleX != NoScale || scaleY != NoScale || width == 0 || height == 0)
            throw new InvalidDataException(
                $"'{_fileName}': {what} has {parts} parts, size {width}x{height}, rotation {rotation}, scale 0x{scaleX:X}, 0x{scaleY:X}; expected one plain part.");

        return new FighterSpriteGroup(part[6], part[7], width, height);
    }

    private static string Entry(int index) => index switch
    {
        < FighterArchiveLoader.ViewCount => $"entry {index} (images of view {index})",
        GroupsEntry => $"entry {index} (groups)",
        DelaysEntry => $"entry {index} (delays)",
        < FirstSequencesEntry + FighterArchiveLoader.ViewCount => $"entry {index} (sequences of view {index - FirstSequencesEntry})",
        StreamsEntry => $"entry {index} (streams)",
        PaletteEntry => $"entry {index} (palette)",
        _ => $"entry {index}",
    };

    private uint ReadWord(uint position, string what) => BinaryPrimitives.ReadUInt32LittleEndian(Bytes(position, sizeof(uint), what));

    private ReadOnlySpan<byte> Bytes(uint position, int count, string what)
    {
        (byte[] source, int offset) = Locate(position, count, what);
        return source.AsSpan(offset, count);
    }

    /// <summary>A value from 0x80000000 is an address in VS.EXE; below, a position in the archive.</summary>
    private (byte[] Source, int Offset) Locate(uint position, int count, string what)
    {
        bool isAddress = position >= FirstAddress;
        byte[] source = isAddress ? _vsExe : _file;
        long offset = isAddress ? (long)position - _exeAddress + ExeHeaderSize : position;
        if (offset < (isAddress ? ExeHeaderSize : 0) || offset + count > source.Length)
            throw new InvalidDataException(
                $"'{_fileName}': {what} points to 0x{position:X}, outside the {(isAddress ? "executable" : $"file (0x{source.Length:X} bytes)")}.");

        return (source, (int)offset);
    }
}
