using System.Buffers.Binary;

namespace DbzLegendsConverter;

/// <summary>
/// One title screen value, read from the immediate field of one MIPS instruction of TITLE.EXE.
/// </summary>
/// <param name="Name">The converter's name for the value.</param>
/// <param name="Address">The instruction's address, as Ghidra shows it in /TITLE.EXE.</param>
/// <param name="Instruction">The instruction's upper half: opcode, rs and rt. The read refuses any other instruction.</param>
/// <param name="Disassembly">The instruction as Ghidra disassembles it, for the error message and the doc.</param>
public sealed record TitleExeConstant(string Name, uint Address, ushort Instruction, string Disassembly)
{
    /// <summary>addiu and slti sign-extend their immediate; andi and ori zero-extend it.</summary>
    public bool IsSigned
    {
        get
        {
            int opcode = Instruction >> 10;
            return opcode switch
            {
                0x09 or 0x0A => true,
                0x0C or 0x0D => false,
                _ => throw new InvalidOperationException($"Constant '{Name}': opcode 0x{opcode:X2} is not addiu, slti, andi or ori."),
            };
        }
    }
}

/// <summary>
/// The title screen's animation values, read from TITLE.EXE at addresses checked in Ghidra (ReVa, 2026-12-22).
/// Every value is checked against the instruction that carries it, so a different executable is refused instead
/// of giving wrong numbers. The values are PSX per-frame steps; the converter turns them into seconds with the
/// measured frame rate.
/// </summary>
public sealed class TitleExeConstants
{
    // UpdateTitleScreen @ 0x80021E28, DrawSpriteGroup @ 0x80048F88, main @ 0x800581DC (SetupGeometry call),
    // RunFrameLoop @ 0x800587A8.
    public static readonly IReadOnlyList<TitleExeConstant> Table = new[]
    {
        // State 0, initialisation.
        new TitleExeConstant(nameof(BandBrightness), 0x80022034, 0x3402, "ori v0,zero,0x60"),
        new TitleExeConstant(nameof(SlideStartOffset), 0x800220B8, 0x3402, "ori v0,zero,0x280"),
        new TitleExeConstant(nameof(BandStartX), 0x800220C4, 0x3402, "ori v0,zero,0x140"),
        // State 1, fade in.
        new TitleExeConstant(nameof(FadeInTarget), 0x800220EC, 0x3403, "ori v1,zero,0x80"),
        new TitleExeConstant(nameof(FadeInStep), 0x800220F0, 0x2442, "addiu v0,v0,0x8"),
        // State 2, slide.
        new TitleExeConstant(nameof(BandSlideStep), 0x80022114, 0x2442, "addiu v0,v0,-0x50"),
        new TitleExeConstant(nameof(SlideStep), 0x80022118, 0x2463, "addiu v1,v1,-0xa0"),
        // State 3, blink and wait.
        new TitleExeConstant(nameof(StartButtonMask), 0x80022160, 0x3042, "andi v0,v0,0x800"),
        new TitleExeConstant(nameof(IdleLimitFrames), 0x800221B0, 0x2842, "slti v0,v0,0x191"),
        new TitleExeConstant(nameof(BlinkPeriodMask), 0x800221CC, 0x3062, "andi v0,v1,0x7"),
        // State 4, fade out: the byte add of 0xf8 is a step of -8.
        new TitleExeConstant(nameof(FadeOutStepByte), 0x8002227C, 0x2442, "addiu v0,v0,0xf8"),
        // Drawing: the group x biases and the band geometry.
        new TitleExeConstant(nameof(PressStartXBias), 0x80022370, 0x24A5, "addiu a1,a1,-0x50"),
        new TitleExeConstant(nameof(LogoXBias), 0x800223A8, 0x2405, "addiu a1,zero,-0x50"),
        new TitleExeConstant(nameof(CopyrightXBias), 0x80022460, 0x24A5, "addiu a1,a1,-0x50"),
        new TitleExeConstant(nameof(BandWidth), 0x8002249C, 0x3404, "ori a0,zero,0x140"),
        new TitleExeConstant(nameof(UpperBandBottom), 0x800224B0, 0x3405, "ori a1,zero,0x58"),
        new TitleExeConstant(nameof(LowerBandBottom), 0x800224C4, 0x3406, "ori a2,zero,0xf0"),
        new TitleExeConstant(nameof(LowerBandTop), 0x800224DC, 0x3404, "ori a0,zero,0xbc"),
        new TitleExeConstant(nameof(BackgroundLeftX), 0x80022544, 0x2405, "addiu a1,zero,-0x50"),
        new TitleExeConstant(nameof(BackgroundRightX), 0x800225A8, 0x3405, "ori a1,zero,0x1b0"),
        // DrawSpriteGroup @ 0x80048F88: a record's local x and y plus 0xff80, truncated to 16 bits, i.e. minus 128.
        new TitleExeConstant(nameof(LocalOriginOffset), 0x80049160, 0x3408, "ori t0,zero,0xff80"),
        // main: SetupGeometry(0xa8, 0x80, ...), the screen offset of the GTE projection.
        new TitleExeConstant(nameof(ScreenOffsetX), 0x800582A4, 0x3404, "ori a0,zero,0xa8"),
        new TitleExeConstant(nameof(ScreenOffsetY), 0x800582A8, 0x3405, "ori a1,zero,0x80"),
        // RunFrameLoop: VSync(3), the delay slot of jal VSync @ 0x800587F4.
        new TitleExeConstant(nameof(FrameVSyncInterval), 0x800587F8, 0x3404, "ori a0,zero,0x3"),
        // RunFrameLoop: SetDefDispEnv(..., 0x140, 0xf0) @ 0x80058858; the height is s4, set at the loop's start and
        // stored as the fifth argument in the call's delay slot.
        new TitleExeConstant(nameof(DisplayWidth), 0x80058854, 0x3407, "ori a3,zero,0x140"),
        new TitleExeConstant(nameof(DisplayHeight), 0x800587D8, 0x3414, "ori s4,zero,0xf0"),
    };

    private const int HeaderSize = 0x800;
    private static readonly byte[] Magic = "PS-X EXE"u8.ToArray();

    private readonly IReadOnlyDictionary<string, int> _values;

    private TitleExeConstants(IReadOnlyDictionary<string, int> values)
    {
        _values = values;
    }

    public int BandBrightness => _values[nameof(BandBrightness)];
    public int SlideStartOffset => _values[nameof(SlideStartOffset)];
    public int BandStartX => _values[nameof(BandStartX)];
    public int FadeInTarget => _values[nameof(FadeInTarget)];
    public int FadeInStep => _values[nameof(FadeInStep)];
    public int BandSlideStep => _values[nameof(BandSlideStep)];
    public int SlideStep => _values[nameof(SlideStep)];
    public int StartButtonMask => _values[nameof(StartButtonMask)];
    public int IdleLimitFrames => _values[nameof(IdleLimitFrames)];
    public int BlinkPeriodMask => _values[nameof(BlinkPeriodMask)];
    public int FadeOutStepByte => _values[nameof(FadeOutStepByte)];
    public int PressStartXBias => _values[nameof(PressStartXBias)];
    public int LogoXBias => _values[nameof(LogoXBias)];
    public int CopyrightXBias => _values[nameof(CopyrightXBias)];
    public int BandWidth => _values[nameof(BandWidth)];
    public int UpperBandBottom => _values[nameof(UpperBandBottom)];
    public int LowerBandBottom => _values[nameof(LowerBandBottom)];
    public int LowerBandTop => _values[nameof(LowerBandTop)];
    public int BackgroundLeftX => _values[nameof(BackgroundLeftX)];
    public int BackgroundRightX => _values[nameof(BackgroundRightX)];
    public int LocalOriginOffset => _values[nameof(LocalOriginOffset)];
    public int ScreenOffsetX => _values[nameof(ScreenOffsetX)];
    public int ScreenOffsetY => _values[nameof(ScreenOffsetY)];
    public int FrameVSyncInterval => _values[nameof(FrameVSyncInterval)];
    public int DisplayWidth => _values[nameof(DisplayWidth)];
    public int DisplayHeight => _values[nameof(DisplayHeight)];

    /// <summary>
    /// What DrawSpriteGroup takes off a record's local x and y: it adds <see cref="LocalOriginOffset"/> and keeps 16 bits,
    /// so the quad's top-left corner sits at (localX - bias, localY - bias) from the group origin, in texels.
    /// </summary>
    public int LocalOriginBias => 0x10000 - LocalOriginOffset;

    /// <summary>The fade-out step as the signed change of the 8-bit fade level.</summary>
    public int FadeOutStep => (sbyte)(byte)FadeOutStepByte;

    /// <summary>The blink toggles when the frame counter's low bits are zero, every mask + 1 frames.</summary>
    public int BlinkPeriodFrames => BlinkPeriodMask + 1;

    /// <summary>
    /// The vertical refresh rate of an NTSC console in non-interlaced mode, psx-spx "GPU Timings", "Vertical Refresh
    /// Rates", NTSC mode on NTSC video clock (https://psx-spx.consoledev.net/graphicsprocessingunitgpu/). The disc is
    /// SLPS (Japan, NTSC), and RunFrameLoop displays 320x240 non-interlaced: SetDefDispEnv @ 0x80074F78 sets
    /// isinter = 0 and the loop passes the DISPENV to PutDispEnv unchanged.
    /// </summary>
    public const double NtscNonInterlacedRefreshHz = 59.826;

    /// <summary>The title screen's frame rate: one game frame every <see cref="FrameVSyncInterval"/> vertical
    /// blanks, measured in PCSX-Redux on 2026-12-22 (202 vblanks for 68 title updates).</summary>
    public double FramesPerSecond => NtscNonInterlacedRefreshHz / FrameVSyncInterval;

    /// <summary>The duration of one game frame, in seconds.</summary>
    public double SecondsPerFrame => 1.0 / FramesPerSecond;

    public int Get(string name) => _values[name];

    /// <exception cref="InvalidDataException">The file is not a PS-X EXE, an address is outside its text, or an
    /// instruction differs; the message names the constant, its address, the expected and the found bytes.</exception>
    public static TitleExeConstants Read(string titleExePath)
    {
        byte[] file = File.ReadAllBytes(titleExePath);
        if (file.Length < HeaderSize || !file.AsSpan(0, Magic.Length).SequenceEqual(Magic))
            throw new InvalidDataException($"'{titleExePath}' is not a PS-X EXE file.");

        uint textAddress = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(0x18));
        uint textSize = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(0x1C));

        var values = new Dictionary<string, int>(Table.Count);
        foreach (TitleExeConstant constant in Table)
        {
            uint delta = constant.Address - textAddress;
            if (constant.Address < textAddress || delta + 4 > textSize || HeaderSize + delta + 4 > file.Length)
                throw new InvalidDataException(
                    $"'{titleExePath}': constant '{constant.Name}' at 0x{constant.Address:X8} is outside the text " +
                    $"(t_addr 0x{textAddress:X8}, t_size 0x{textSize:X}).");

            int offset = HeaderSize + (int)delta;
            uint word = BinaryPrimitives.ReadUInt32LittleEndian(file.AsSpan(offset));
            if ((word >> 16) != constant.Instruction)
                throw new InvalidDataException(
                    $"'{titleExePath}': constant '{constant.Name}' at 0x{constant.Address:X8} (file offset 0x{offset:X}): " +
                    $"expected '{constant.Disassembly}', bytes ?? ?? {constant.Instruction & 0xFF:X2} {constant.Instruction >> 8:X2}, " +
                    $"found bytes {Convert.ToHexString(file, offset, 4).ToUpperInvariant().Insert(6, " ").Insert(4, " ").Insert(2, " ")}.");

            ushort immediate = (ushort)word;
            values.Add(constant.Name, constant.IsSigned ? (short)immediate : immediate);
        }

        return new TitleExeConstants(values);
    }
}
