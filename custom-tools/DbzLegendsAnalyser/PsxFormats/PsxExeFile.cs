using System.Buffers.Binary;

namespace PsxTools;

/// <summary>A PS-X EXE file, read by the addresses its text is loaded at.</summary>
public sealed class PsxExeFile
{
    private const int HeaderSize = 0x800;
    private static readonly byte[] Magic = "PS-X EXE"u8.ToArray();

    private readonly byte[] _file;
    private readonly string _name;

    /// <param name="name">What error messages call the file.</param>
    /// <exception cref="InvalidDataException">The bytes are not a PS-X EXE.</exception>
    public PsxExeFile(byte[] file, string name)
    {
        if (file.Length < HeaderSize || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new InvalidDataException($"'{name}' is not a PS-X EXE file.");

        _file = file;
        _name = name;
        TextAddress = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(0x18));
        TextSize = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(0x1C));
    }

    public uint TextAddress { get; }

    public uint TextSize { get; }

    public static PsxExeFile Open(string path) => new(File.ReadAllBytes(path), path);

    /// <summary>Where the byte loaded at <paramref name="address"/> is in the file.</summary>
    public long FileOffset(uint address) => HeaderSize + ((long)address - TextAddress);

    /// <summary>The <paramref name="length"/> bytes loaded at <paramref name="address"/>.</summary>
    /// <param name="what">What the bytes are, for the error message.</param>
    /// <exception cref="InvalidDataException">The range is not entirely inside the file's text.</exception>
    public ReadOnlySpan<byte> Read(uint address, int length, string? what = null)
    {
        long delta = (long)address - TextAddress;
        if (delta < 0 || delta + length > TextSize || HeaderSize + delta + length > _file.Length)
            throw new InvalidDataException(
                $"'{_name}': {(what is null ? "" : $"'{what}' at ")}0x{address:X8} (+0x{length:X}) is outside the text " +
                $"(t_addr 0x{TextAddress:X8}, t_size 0x{TextSize:X}).");

        return _file.AsSpan((int)FileOffset(address), length);
    }

    /// <summary>The <paramref name="count"/> signed 16-bit values loaded at <paramref name="address"/>.</summary>
    /// <param name="what">What the values are, for the error message.</param>
    /// <exception cref="InvalidDataException">The range is not entirely inside the file's text.</exception>
    public short[] ReadInt16s(uint address, int count, string? what = null)
    {
        ReadOnlySpan<byte> bytes = Read(address, checked(count * sizeof(short)), what);
        var values = new short[count];
        for (int i = 0; i < count; i++)
            values[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(i * sizeof(short))..]);

        return values;
    }
}
