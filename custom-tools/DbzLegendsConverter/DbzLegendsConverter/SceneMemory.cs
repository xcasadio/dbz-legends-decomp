using System.Buffers.Binary;

namespace DbzLegendsConverter;

/// <summary>
/// The data a super attack scene works on, at the game's own addresses: the files point to each other by address, and a
/// state can then be compared byte for byte with one read in the game.
/// </summary>
public sealed class SceneMemory
{
    private readonly record struct Region(uint Address, byte[] Data);

    private readonly List<Region> _regions = [];

    /// <summary>Adds a zone; the bytes are used as they are, not copied.</summary>
    public byte[] Map(uint address, byte[] data)
    {
        foreach (Region region in _regions)
        {
            if (address < region.Address + region.Data.Length && region.Address < address + data.Length)
                throw new ArgumentException($"The zone at 0x{address:X8} covers the one at 0x{region.Address:X8}.", nameof(address));
        }

        _regions.Add(new Region(address, data));
        return data;
    }

    public byte ReadU8(uint address) => Locate(address, 1)[0];
    public ushort ReadU16(uint address) => BinaryPrimitives.ReadUInt16LittleEndian(Locate(address, 2));
    public short ReadS16(uint address) => (short)ReadU16(address);
    public uint ReadU32(uint address) => BinaryPrimitives.ReadUInt32LittleEndian(Locate(address, 4));
    public int ReadS32(uint address) => (int)ReadU32(address);
    public void WriteU8(uint address, int value) => Locate(address, 1)[0] = (byte)value;
    public void WriteU16(uint address, int value) => BinaryPrimitives.WriteUInt16LittleEndian(Locate(address, 2), (ushort)value);
    public void WriteU32(uint address, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(Locate(address, 4), value);
    public void WriteS32(uint address, int value) => WriteU32(address, (uint)value);
    public ScenePoint ReadPoint(uint address) => new(ReadS16(address), ReadS16(address + 2), ReadS16(address + 4));

    public void WritePoint(uint address, ScenePoint point)
    {
        WriteU16(address, point.X);
        WriteU16(address + 2, point.Y);
        WriteU16(address + 4, point.Z);
    }

    private Span<byte> Locate(uint address, int length)
    {
        foreach (Region region in _regions)
        {
            if (address >= region.Address && address + length <= region.Address + region.Data.Length)
                return region.Data.AsSpan((int)(address - region.Address), length);
        }

        throw new InvalidDataException($"The scene reads or writes the address 0x{address:X8}, which holds none of its data.");
    }
}

/// <summary>Three 16-bit values in the game's axes, y down: a place, or the three angles of a rotation (4096 = one turn).</summary>
public readonly record struct ScenePoint(short X, short Y, short Z)
{
    public ScenePoint(int x, int y, int z) : this((short)x, (short)y, (short)z)
    {
    }
}
