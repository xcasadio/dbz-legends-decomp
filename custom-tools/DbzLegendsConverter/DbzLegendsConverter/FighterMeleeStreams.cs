using System.Buffers.Binary;
using System.Security.Cryptography;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The animation streams of the attacks and of the reactions in VS.EXE, which every fighter shares. A stream is a list of
/// records: first and last step, payload size, operation, payload (docs/FIGHTER_MELEE_COMBAT.md). The streams are checked in
/// full, and the converter reads its values in their records. No stream goes to the project.
/// </summary>
public static class FighterMeleeStreams
{
    /// <summary>The operations whose values the converter reads.</summary>
    public enum Operation : byte
    {
        Move = 0,
        MoveAlong = 4,
        BranchIf = 5,
        MoveBy = 7,
        StartEffect = 9,
        PlaceAt = 10,
        BranchOnStep = 14,
        HitTest = 16,
        End = 0xFF,
    }

    private const int HeaderSize = 6;
    private const ushort EndMark = 0xFFFF;

    /// <summary>The states of the game, the place of their streams, and the first bytes of their SHA-256.</summary>
    public static readonly IReadOnlyList<(int State, uint Address, int Size, string Hash)> States =
    [
        (0x13, 0x80102CB0, 220, "09605EEA5C0FB7E3"),
        (0x14, 0x80102D8C, 220, "4FCBE39569C7F20B"),
        (0x17, 0x801029E4, 192, "E390DAFC2DB6A0FF"),
        (0x18, 0x80103768, 196, "2BB95E624AD57864"),
        (0x19, 0x8010382C, 580, "DBA5F814160E54E3"),
        (0x1A, 0x80104560, 212, "29CD83626375CC34"),
        (0x1F, 0x80103D74, 308, "75343CAC63BA4AF5"),
        (0x21, 0x80104C70, 556, "C7625AB7A39C59C2"),
        (0x22, 0x80103EE8, 168, "113DF36522333FF0"),
        (0x23, 0x80104634, 448, "B065F8F43712AAB4"),
        (0x24, 0x801047F4, 508, "F71659D657951037"),
        (0x25, 0x801049F0, 640, "CEE7A442E571D26A"),
        (0x26, 0x80102E68, 1112, "2364538B20935519"),
        (0x27, 0x801032C0, 1192, "903B28DE40DC87EA"),
        (0x28, 0x80103F90, 1488, "17699298AC0A46E1"),
        (0x2A, 0x80104EB4, 480, "B4113E469991D90D"),
        // The stagger starts in the middle of its bytes: the attacks that are stopped join them at 0x80103A70.
        (0x16, 0x80103AA0, 364, "F561106E8C0A9061"),
    ];

    /// <exception cref="InvalidDataException">A stream is another one; the message names the file and the state.</exception>
    public static void Check(PsxExecutable executable, string file)
    {
        ArgumentNullException.ThrowIfNull(executable);
        foreach ((int state, uint address, int size, string hash) in States)
        {
            string found = Convert.ToHexString(SHA256.HashData(executable.ReadBytes($"state 0x{state:X2}", address, size)))[..hash.Length];
            if (found != hash)
                throw new InvalidDataException(
                    $"'{file}': the animation stream of the state 0x{state:X2} at 0x{address:X8} is not the expected one: SHA-256 {found}, expected {hash}.");
        }
    }

    /// <exception cref="InvalidDataException">The archive uses another stream; the message names it and the state.</exception>
    public static void Check(FighterArchive archive, string file)
    {
        ArgumentNullException.ThrowIfNull(archive);
        foreach ((int state, uint address, _, _) in States)
        {
            if (archive.StreamAddress(state) != address)
                throw new InvalidDataException(
                    $"'{file}': the animation stream of the state 0x{state:X2} is at 0x{archive.StreamAddress(state):X8}, expected 0x{address:X8}.");
        }
    }

    /// <summary>One record of the streams of an executable.</summary>
    public readonly record struct Record(int FirstStep, int LastStep, byte[] Payload)
    {
        /// <summary>How many steps the record is active for.</summary>
        public int Steps => LastStep - FirstStep + 1;

        public int Value(int position) => BinaryPrimitives.ReadInt16LittleEndian(Payload.AsSpan(position));
    }

    /// <summary>The first and last steps of a record, and its payload.</summary>
    /// <exception cref="InvalidDataException">There is another operation at this address.</exception>
    public static Record Read(PsxExecutable executable, uint address, Operation operation)
    {
        ArgumentNullException.ThrowIfNull(executable);
        string name = $"the record {operation}";
        // The mark of the end of a stream has nothing but the last step.
        ReadOnlySpan<byte> header = executable.ReadBytes(name, address, operation == Operation.End ? sizeof(uint) : HeaderSize);
        ushort first = BinaryPrimitives.ReadUInt16LittleEndian(header);
        ushort last = BinaryPrimitives.ReadUInt16LittleEndian(header[sizeof(ushort)..]);
        if (operation == Operation.End)
            return first == EndMark ? new Record(1, last, []) : throw Unexpected(address, name);
        if (first == EndMark || header[5] != (byte)operation)
            throw Unexpected(address, name);
        return new Record(first, last, executable.ReadBytes(name, address + HeaderSize, header[4]).ToArray());
    }

    private static InvalidDataException Unexpected(uint address, string name) => new($"0x{address:X8} does not hold {name}.");
}
