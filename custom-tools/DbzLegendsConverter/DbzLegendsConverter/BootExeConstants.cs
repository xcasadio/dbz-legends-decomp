using System.Buffers.Binary;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The default options, which SLPS_003.55 writes at boot in FUN_8002165C @ 0x8002165C, each checked against the
/// instructions that write them.
/// </summary>
public sealed class BootExeConstants
{
    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // FUN_8002165C: the registers it fills both tables of 14 button masks from, in table order.
        new ExeConstant("mask.0", 0x8002166C, 0x340F, "ori t7,zero,0x20"),
        new ExeConstant("mask.1", 0x80021670, 0x340E, "ori t6,zero,0x80"),
        new ExeConstant("mask.2", 0x80021674, 0x340D, "ori t5,zero,0x10"),
        new ExeConstant("mask.3", 0x80021678, 0x340C, "ori t4,zero,0x40"),
        new ExeConstant("mask.4", 0x8002167C, 0x340B, "ori t3,zero,0x2000"),
        new ExeConstant("mask.5", 0x80021680, 0x340A, "ori t2,zero,0x8000"),
        new ExeConstant("mask.6", 0x80021684, 0x3409, "ori t1,zero,0x1000"),
        new ExeConstant("mask.7", 0x80021688, 0x3408, "ori t0,zero,0x4000"),
        new ExeConstant("mask.8", 0x8002168C, 0x3407, "ori a3,zero,0x100"),
        new ExeConstant("mask.9", 0x80021690, 0x3406, "ori a2,zero,0x800"),
        new ExeConstant("mask.10", 0x80021694, 0x3405, "ori a1,zero,0x8"),
        new ExeConstant("mask.11", 0x80021698, 0x3404, "ori a0,zero,0x2"),
        new ExeConstant("mask.12", 0x8002169C, 0x3403, "ori v1,zero,0x4"),
        new ExeConstant("mask.13", 0x80021668, 0x3402, "ori v0,zero,0x1"),
    };

    public const int ButtonCount = 14;

    // "sh reg,offset(at)" after "lui at,0x8020", two instructions a store.
    private const uint DifficultyStoreAddress = 0x80021704;
    private const uint AudioStoreAddress = 0x8002170C;
    private const uint FirstMaskStoreAddress = 0x80021714;
    private const ushort DifficultyOffset = 0xF01C;
    private const ushort AudioOffset = 0xF01E;
    private const ushort FirstMaskOffset = 0xF020;

    private readonly IReadOnlyDictionary<string, int> _values;

    private BootExeConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
        ButtonMasks = Enumerable.Range(0, ButtonCount).Select(index => values[$"mask.{index}"]).ToArray();
    }

    public int Get(string name) => _values[name];

    /// <summary>0x801FF01C: 0 is the first difficulty. The game stores the register zero, which the read checks.</summary>
    public int Difficulty => 0;

    /// <summary>0x801FF01E: 0 is stereo. The game stores the register zero, which the read checks.</summary>
    public int AudioOutput => 0;

    /// <summary>
    /// The 14 masks of 0x801FF020 (player 1) and 0x801FF03C (player 2), which are the same: the place is the button, the
    /// mask is the action.
    /// </summary>
    public IReadOnlyList<int> ButtonMasks { get; }

    /// <exception cref="InvalidDataException">The file is not a PS-X EXE, or an instruction differs; the message names
    /// the value and its address.</exception>
    public static BootExeConstants Read(string bootExePath)
    {
        byte[] file = File.ReadAllBytes(bootExePath);
        IReadOnlyDictionary<string, int> values = PsxExecutable.FromBytes(file, bootExePath).ReadConstants(Table);
        var exe = new PsxExeFile(file, bootExePath);

        CheckStore(exe, bootExePath, "difficulty", DifficultyStoreAddress, register: 0, DifficultyOffset);
        CheckStore(exe, bootExePath, "audio output", AudioStoreAddress, register: 0, AudioOffset);
        for (int store = 0; store < ButtonCount * 2; store++)
        {
            // The register of the store is the one the constant's instruction loads (its rt field).
            int register = Table[store % ButtonCount].Instruction & 0x1F;
            CheckStore(exe, bootExePath, $"button mask {store}", FirstMaskStoreAddress + (uint)store * 8,
                register, (ushort)(FirstMaskOffset + store * 2));
        }

        return new BootExeConstants(values);
    }

    private static void CheckStore(PsxExeFile exe, string exeName, string what, uint address, int register, ushort offset)
    {
        uint expected = 0xA4200000u | (uint)register << 16 | offset;
        uint found = BinaryPrimitives.ReadUInt32LittleEndian(exe.Read(address, 4));
        if (found != expected)
            throw new InvalidDataException(
                $"'{exeName}': the store of the default {what} at 0x{address:X8}: expected 0x{expected:X8}, found 0x{found:X8}.");
    }
}
