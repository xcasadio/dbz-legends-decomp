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

    /// <summary>The <paramref name="length"/> bytes loaded at <paramref name="address"/>.</summary>
    /// <exception cref="InvalidDataException">The range is not entirely inside the file's text.</exception>
    public ReadOnlySpan<byte> Read(uint address, int length)
    {
        long delta = (long)address - TextAddress;
        if (delta < 0 || delta + length > TextSize || HeaderSize + delta + length > _file.Length)
            throw new InvalidDataException(
                $"'{_name}': 0x{address:X8} (+0x{length:X}) is outside the text " +
                $"(t_addr 0x{TextAddress:X8}, t_size 0x{TextSize:X}).");

        return _file.AsSpan(HeaderSize + (int)delta, length);
    }
}
