using System.Buffers.Binary;

namespace PsxTools;

/// <summary>One command of a scene stream. <see cref="Words"/> holds all its 16-bit words, the first one included.</summary>
public readonly record struct SceneCommand(int Offset, ushort[] Words)
{
    public byte Opcode => (byte)Words[0];
    public byte Flags => (byte)(Words[0] >> 8);
    public int ByteLength => Words.Length * sizeof(ushort);
}

/// <summary>
/// Reads the commands of the scene streams of CH_BIN1, CH_BIN2 and CH_BIN3. The handlers are in the table 0x800822F4 of
/// VS.EXE. The lengths come from the handler bodies: they are those of scene_opcode_lengths.json, on the branch
/// xcasadio/remove-psxram-class, which cites the lines for each opcode.
/// </summary>
public static class SceneCommandReader
{
    public const byte MaxOpcode = 0x32;
    public const byte BitCheck = 0x17, EndStream = 0x19, If = 0x23;

    private const int HeaderSlotSize = sizeof(uint);
    private const ushort LabelMask = 0x0FFF, IfLabelFlag = 0x8000, IfJumpFlag = 0x4000;

    /// <exception cref="InvalidDataException">The command is unknown or runs past the end; the message names the file and
    /// the position.</exception>
    public static SceneCommand Read(ReadOnlySpan<byte> file, int offset, string fileName)
    {
        ushort first = ReadWord(file, offset, fileName);
        int count = CountWords(file, offset, first, fileName);
        var words = new ushort[count];
        for (int i = 0; i < count; i++)
            words[i] = ReadWord(file, offset + i * sizeof(ushort), fileName);
        return new SceneCommand(offset, words);
    }

    /// <summary>Every command the streams of the file can reach, by position: both ways of each condition are followed.</summary>
    /// <exception cref="InvalidDataException">A command is unknown or runs past the end.</exception>
    public static IReadOnlyDictionary<int, SceneCommand> ReadReachable(ChBinFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var commands = new SortedDictionary<int, SceneCommand>();
        var visited = new HashSet<int>();
        var starts = new Stack<int>();
        foreach (ChBinEntry entry in file.Entries)
        {
            if (entry.PtrAnimStream == 0)
                continue;

            int start = entry.AnimStreamFileOffset
                ?? throw new InvalidDataException($"'{file.SourceName}': the stream of the entry {entry.Index} is outside the file.");
            if (ReadWord(file.Data, start, file.SourceName) != 0)
                throw new InvalidDataException($"'{file.SourceName}': the stream at 0x{start:X} does not start with 0.");
            starts.Push(start + 2 * sizeof(ushort));
        }

        while (starts.TryPop(out int position))
        {
            while (visited.Add(position))
            {
                if (ReadWord(file.Data, position, file.SourceName) == 0)
                {
                    position += 2 * sizeof(ushort);
                    continue;
                }

                SceneCommand command = Read(file.Data, position, file.SourceName);
                commands.Add(position, command);
                if (command.Opcode == EndStream)
                    break;

                if (command.Opcode == If)
                {
                    foreach (int target in IfTargets(file.Data, command, file.SourceName))
                        starts.Push(target);
                    break;
                }

                if (command.Opcode == BitCheck && (command.Flags & 0xC0) == 0x80)
                    starts.Push(JumpTarget(file, command));

                position += command.ByteLength;
            }
        }

        return commands;
    }

    /// <summary>Where the jump of a <see cref="BitCheck"/> goes: a word of the file header holds the address.</summary>
    public static int JumpTarget(ChBinFile file, SceneCommand command)
    {
        int slot = (short)command.Words[2] * HeaderSlotSize;
        if (slot >= 0 && slot + sizeof(uint) <= file.Data.Length
            && ChBinLoader.TryPointerToFileOffset(BinaryPrimitives.ReadUInt32LittleEndian(file.Data.AsSpan(slot)), file.Data.Length, out int target))
            return target;

        throw new InvalidDataException($"'{file.SourceName}': the jump at 0x{command.Offset:X} goes outside the file.");
    }

    /// <summary>
    /// Where an <see cref="If"/> goes: when it holds, then when it does not. A label or a jump has only one target.
    /// </summary>
    public static int[] IfTargets(ReadOnlySpan<byte> file, SceneCommand command, string fileName)
    {
        ushort word = command.Words[0];
        int label = word & LabelMask, next = command.Offset + command.ByteLength;
        if ((word & IfJumpFlag) != 0)
            return [FindWord(file, next, 0xFFFF, IfLabelFlag | label, command, fileName)];
        if ((word & IfLabelFlag) != 0)
            return [next];
        return [next, FindWord(file, next, LabelMask, label, command, fileName)];
    }

    private static int FindWord(ReadOnlySpan<byte> file, int position, int mask, int value, SceneCommand command, string fileName)
    {
        for (; position + sizeof(ushort) <= file.Length; position += sizeof(ushort))
        {
            if ((ReadWord(file, position, fileName) & mask) == value)
                return position + sizeof(ushort);
        }

        throw new InvalidDataException($"'{fileName}': the condition at 0x{command.Offset:X} has no label 0x{value:X}.");
    }

    private static int CountWords(ReadOnlySpan<byte> file, int offset, ushort first, string fileName)
    {
        bool high = (first & 0x8000) != 0;
        switch ((byte)first)
        {
            case 0x01 or 0x19 or 0x2C:
                return 1;
            case 0x02 or 0x0A or 0x11 or 0x15 or 0x16 or 0x2A or 0x2D or 0x2E or 0x30:
                return 2;
            case 0x10 or 0x12 or 0x18 or 0x1E or 0x22 or 0x26 or 0x28:
                return 3;
            case 0x09 or 0x0D or 0x0E or 0x0F or 0x1D or 0x1F or 0x29 or 0x2B:
                return 4;
            case 0x20:
                return 6;
            case 0x03 or 0x1A or 0x1B or 0x1C or 0x31:
                return 7;
            case 0x05:
                return high ? 1 : 4;
            case 0x06 or 0x07 or 0x08:
                return 2 + CountOperands(ReadWord(file, offset + 2, fileName), 3);
            case 0x0B:
                return high ? 7 : 1;
            case 0x0C or 0x27:
                return high ? 1 : 5;
            case 0x13:
                return CountOperands(ReadWord(file, offset + 4, fileName), 3) == 3 ? 5 : 4;
            case 0x14:
                return first >> 8 == 2 ? 3 : 2;
            case BitCheck:
                return (first & 0xC000) == 0x8000 ? 4 : 2;
            case 0x21:
                return high ? 1 : 3;
            case If:
                return (first & 0xC000) == 0 ? 3 : 1;
            case 0x25:
                return 5 + CountOperands(ReadWord(file, offset + 4, fileName), 3)
                    + CountOperands(ReadWord(file, offset + 6, fileName), 3) + CountOperands(ReadWord(file, offset + 8, fileName), 2);
            case 0x2F:
                return (first & 0xC000) == 0x8000 ? 1 : 2;
            case 0x32:
                return (first & 0xC000) == 0x8000 ? 2 : 1;
            default:
                throw new InvalidDataException($"'{fileName}': unknown scene command 0x{(byte)first:X2} at 0x{offset:X}.");
        }
    }

    /// <summary>Each field of 5 bits is an operator; 0xF in its low bits means that it has no operand.</summary>
    private static int CountOperands(ushort fields, int count)
        => Enumerable.Range(0, count).Count(i => (fields >> (5 * i) & 0xF) != 0xF);

    private static ushort ReadWord(ReadOnlySpan<byte> file, int offset, string fileName)
    {
        if (offset < 0 || offset + sizeof(ushort) > file.Length)
            throw new InvalidDataException($"'{fileName}': the scene stream runs outside the file at 0x{offset:X}.");
        return BinaryPrimitives.ReadUInt16LittleEndian(file[offset..]);
    }
}
