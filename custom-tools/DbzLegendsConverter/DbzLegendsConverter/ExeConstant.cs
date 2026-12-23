using System.Buffers.Binary;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// One value read from the immediate field of one MIPS instruction of an executable of the game.
/// </summary>
/// <param name="Name">The converter's name for the value.</param>
/// <param name="Address">The instruction's address, as Ghidra shows it.</param>
/// <param name="Instruction">The instruction's upper half: opcode, rs and rt. The read refuses any other instruction.</param>
/// <param name="Disassembly">The instruction as Ghidra disassembles it, for the error message and the doc.</param>
public sealed record ExeConstant(string Name, uint Address, ushort Instruction, string Disassembly)
{
    /// <summary>addiu and slti sign-extend their immediate; andi and ori zero-extend it, and lui takes it as it is.</summary>
    public bool IsSigned
    {
        get
        {
            int opcode = Instruction >> 10;
            return opcode switch
            {
                0x09 or 0x0A => true,
                0x0C or 0x0D or 0x0F => false,
                _ => throw new InvalidOperationException($"Constant '{Name}': opcode 0x{opcode:X2} is not addiu, slti, andi, ori or lui."),
            };
        }
    }

    /// <summary>
    /// Reads every constant of a table. Every value is checked against the instruction that carries it, so a different
    /// executable is refused instead of giving wrong numbers.
    /// </summary>
    /// <param name="exeName">What error messages call the file.</param>
    /// <exception cref="InvalidDataException">An address is outside the text, or an instruction differs; the message names
    /// the constant, its address, the expected and the found bytes.</exception>
    public static IReadOnlyDictionary<string, int> ReadAll(PsxExeFile exe, string exeName, IReadOnlyList<ExeConstant> table)
    {
        var values = new Dictionary<string, int>(table.Count);
        foreach (ExeConstant constant in table)
        {
            ReadOnlySpan<byte> bytes = exe.Read(constant.Address, 4);
            uint word = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
            if ((word >> 16) != constant.Instruction)
                throw new InvalidDataException(
                    $"'{exeName}': constant '{constant.Name}' at 0x{constant.Address:X8}: " +
                    $"expected '{constant.Disassembly}', bytes ?? ?? {constant.Instruction & 0xFF:X2} {constant.Instruction >> 8:X2}, " +
                    $"found bytes {bytes[0]:X2} {bytes[1]:X2} {bytes[2]:X2} {bytes[3]:X2}.");

            ushort immediate = (ushort)word;
            values.Add(constant.Name, constant.IsSigned ? (short)immediate : immediate);
        }

        return values;
    }
}
