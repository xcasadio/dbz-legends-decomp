using System.Buffers.Binary;

namespace DbzLegendsConverter;

/// <summary>
/// One value read from the immediate field, or the shift, of one MIPS instruction of an executable of the disc.
/// </summary>
/// <param name="Name">The converter's name for the value.</param>
/// <param name="Address">The instruction's address, as Ghidra shows it.</param>
/// <param name="Instruction">The instruction's upper half: opcode, rs and rt. The read refuses any other instruction.</param>
/// <param name="Disassembly">The instruction as disassembled, for the error message and the doc.</param>
public sealed record ExeConstant(string Name, uint Address, ushort Instruction, string Disassembly)
{
    /// <summary>sll has its shift in the lower half, between rd and a function code of 0.</summary>
    public bool IsShift => Instruction >> 10 == 0;

    /// <summary>addiu, slti and sltiu sign-extend their immediate; andi and ori zero-extend it, and lui takes it as it is.</summary>
    public bool IsSigned
    {
        get
        {
            int opcode = Instruction >> 10;
            return opcode switch
            {
                0x09 or 0x0A or 0x0B => true,
                0x0C or 0x0D or 0x0F => false,
                _ => throw new InvalidOperationException($"Constant '{Name}': opcode 0x{opcode:X2} is not addiu, slti, sltiu, andi, ori or lui."),
            };
        }
    }
}

/// <summary>
/// A calculation of the game that several MIPS instructions carry: a multiplication by shifts and additions, a division
/// by a multiplication. The factors are written in the converter, and these instructions are checked in full.
/// </summary>
/// <param name="Name">The converter's name for the calculation.</param>
/// <param name="Address">The address of the first instruction, as Ghidra shows it.</param>
/// <param name="Words">The instructions, one after the other.</param>
public sealed record ExeFormula(string Name, uint Address, params uint[] Words);

/// <summary>
/// A PS-X EXE file of the disc, read by address. Every constant is checked against the instruction that carries it, so
/// a different executable is refused instead of giving wrong numbers.
/// </summary>
public sealed class PsxExecutable
{
    private const int HeaderSize = 0x800;
    private static readonly byte[] Magic = "PS-X EXE"u8.ToArray();

    private readonly string _path;
    private readonly byte[] _file;
    private readonly uint _textAddress;
    private readonly uint _textSize;

    private PsxExecutable(string path, byte[] file)
    {
        _path = path;
        _file = file;
        _textAddress = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(0x18));
        _textSize = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(0x1C));
    }

    /// <exception cref="InvalidDataException">The file is not a PS-X EXE.</exception>
    public static PsxExecutable Open(string path) => FromBytes(File.ReadAllBytes(path), path);

    /// <param name="path">What error messages call the file.</param>
    /// <exception cref="InvalidDataException">The bytes are not a PS-X EXE.</exception>
    public static PsxExecutable FromBytes(byte[] file, string path)
    {
        if (file.Length < HeaderSize || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new InvalidDataException($"'{path}' is not a PS-X EXE file.");

        return new PsxExecutable(path, file);
    }

    /// <summary>Reads the immediate of every constant of the table, by name.</summary>
    /// <exception cref="InvalidDataException">An address is outside the text, or an instruction differs; the message
    /// names the constant, its address, the expected and the found bytes.</exception>
    public IReadOnlyDictionary<string, int> ReadConstants(IReadOnlyList<ExeConstant> table)
    {
        var values = new Dictionary<string, int>(table.Count);
        foreach (ExeConstant constant in table)
        {
            int offset = FileOffset(constant.Name, constant.Address, sizeof(uint));
            uint word = BinaryPrimitives.ReadUInt32LittleEndian(_file.AsSpan(offset));
            if ((word >> 16) != constant.Instruction || constant.IsShift && (word & 0x3F) != 0)
                throw new InvalidDataException(
                    $"'{_path}': constant '{constant.Name}' at 0x{constant.Address:X8} (file offset 0x{offset:X}): " +
                    $"expected '{constant.Disassembly}', bytes ?? ?? {constant.Instruction & 0xFF:X2} {constant.Instruction >> 8:X2}, " +
                    $"found bytes {Convert.ToHexString(_file, offset, 4).Insert(6, " ").Insert(4, " ").Insert(2, " ")}.");

            ushort immediate = (ushort)word;
            if (constant.IsShift)
                values.Add(constant.Name, immediate >> 6 & 0x1F);
            else
                values.Add(constant.Name, constant.IsSigned ? (short)immediate : immediate);
        }

        return values;
    }

    /// <summary>Checks that the file holds every instruction of the formulas.</summary>
    /// <exception cref="InvalidDataException">An instruction differs; the message names the formula, the address, the
    /// expected and the found words.</exception>
    public void CheckFormulas(IReadOnlyList<ExeFormula> formulas)
    {
        foreach (ExeFormula formula in formulas)
        {
            uint[] words = ReadWords(formula.Name, formula.Address, formula.Words.Length);
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i] != formula.Words[i])
                    throw new InvalidDataException(
                        $"'{_path}': formula '{formula.Name}' at 0x{formula.Address + i * sizeof(uint):X8}: " +
                        $"expected 0x{formula.Words[i]:X8}, found 0x{words[i]:X8}.");
            }
        }
    }

    /// <summary>Reads consecutive 32-bit words of a data table.</summary>
    /// <exception cref="InvalidDataException">The table is outside the text; the message names it.</exception>
    public uint[] ReadWords(string name, uint address, int count)
    {
        ReadOnlySpan<byte> bytes = ReadBytes(name, address, checked(count * sizeof(uint)));
        var words = new uint[count];
        for (int i = 0; i < count; i++)
            words[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes[(i * sizeof(uint))..]);

        return words;
    }

    /// <summary>Reads the bytes of a data record or table.</summary>
    /// <exception cref="InvalidDataException">The bytes are outside the text; the message names them.</exception>
    public ReadOnlySpan<byte> ReadBytes(string name, uint address, int count) => _file.AsSpan(FileOffset(name, address, count), count);

    private int FileOffset(string name, uint address, int byteCount)
    {
        uint delta = address - _textAddress;
        if (address < _textAddress || delta + byteCount > _textSize || HeaderSize + delta + byteCount > _file.Length)
            throw new InvalidDataException(
                $"'{_path}': constant '{name}' at 0x{address:X8} is outside the text " +
                $"(t_addr 0x{_textAddress:X8}, t_size 0x{_textSize:X}).");

        return HeaderSize + (int)delta;
    }
}
