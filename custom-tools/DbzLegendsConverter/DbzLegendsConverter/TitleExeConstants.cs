using PsxTools;

namespace DbzLegendsConverter;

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
    public static readonly IReadOnlyList<ExeConstant> Table = new[]
    {
        // State 0, initialisation.
        new ExeConstant(nameof(BandBrightness), 0x80022034, 0x3402, "ori v0,zero,0x60"),
        new ExeConstant(nameof(SlideStartOffset), 0x800220B8, 0x3402, "ori v0,zero,0x280"),
        new ExeConstant(nameof(BandStartX), 0x800220C4, 0x3402, "ori v0,zero,0x140"),
        // State 1, fade in.
        new ExeConstant(nameof(FadeInTarget), 0x800220EC, 0x3403, "ori v1,zero,0x80"),
        new ExeConstant(nameof(FadeInStep), 0x800220F0, 0x2442, "addiu v0,v0,0x8"),
        // State 2, slide.
        new ExeConstant(nameof(BandSlideStep), 0x80022114, 0x2442, "addiu v0,v0,-0x50"),
        new ExeConstant(nameof(SlideStep), 0x80022118, 0x2463, "addiu v1,v1,-0xa0"),
        // State 3, blink and wait.
        new ExeConstant(nameof(StartButtonMask), 0x80022160, 0x3042, "andi v0,v0,0x800"),
        new ExeConstant(nameof(IdleLimitFrames), 0x800221B0, 0x2842, "slti v0,v0,0x191"),
        new ExeConstant(nameof(BlinkPeriodMask), 0x800221CC, 0x3062, "andi v0,v1,0x7"),
        // State 4, fade out: the byte add of 0xf8 is a step of -8.
        new ExeConstant(nameof(FadeOutStepByte), 0x8002227C, 0x2442, "addiu v0,v0,0xf8"),
        // Drawing: the group x biases and the band geometry.
        new ExeConstant(nameof(PressStartXBias), 0x80022370, 0x24A5, "addiu a1,a1,-0x50"),
        new ExeConstant(nameof(LogoXBias), 0x800223A8, 0x2405, "addiu a1,zero,-0x50"),
        new ExeConstant(nameof(CopyrightXBias), 0x80022460, 0x24A5, "addiu a1,a1,-0x50"),
        new ExeConstant(nameof(BandWidth), 0x8002249C, 0x3404, "ori a0,zero,0x140"),
        new ExeConstant(nameof(UpperBandBottom), 0x800224B0, 0x3405, "ori a1,zero,0x58"),
        new ExeConstant(nameof(LowerBandBottom), 0x800224C4, 0x3406, "ori a2,zero,0xf0"),
        new ExeConstant(nameof(LowerBandTop), 0x800224DC, 0x3404, "ori a0,zero,0xbc"),
        new ExeConstant(nameof(BackgroundLeftX), 0x80022544, 0x2405, "addiu a1,zero,-0x50"),
        new ExeConstant(nameof(BackgroundRightX), 0x800225A8, 0x3405, "ori a1,zero,0x1b0"),
        // DrawSpriteGroup @ 0x80048F88: a record's local x and y plus 0xff80, truncated to 16 bits, i.e. minus 128.
        new ExeConstant(nameof(LocalOriginOffset), 0x80049160, 0x3408, "ori t0,zero,0xff80"),
        // main: SetupGeometry(0xa8, 0x80, ...), the screen offset of the GTE projection.
        new ExeConstant(nameof(ScreenOffsetX), 0x800582A4, 0x3404, "ori a0,zero,0xa8"),
        new ExeConstant(nameof(ScreenOffsetY), 0x800582A8, 0x3405, "ori a1,zero,0x80"),
        // RunFrameLoop: VSync(3), the delay slot of jal VSync @ 0x800587F4.
        new ExeConstant(nameof(FrameVSyncInterval), 0x800587F8, 0x3404, "ori a0,zero,0x3"),
        // RunFrameLoop: SetDefDispEnv(..., 0x140, 0xf0) @ 0x80058858; the height is s4, set at the loop's start and
        // stored as the fifth argument in the call's delay slot.
        new ExeConstant(nameof(DisplayWidth), 0x80058854, 0x3407, "ori a3,zero,0x140"),
        new ExeConstant(nameof(DisplayHeight), 0x800587D8, 0x3414, "ori s4,zero,0xf0"),
    };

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
        => new(ExeConstant.ReadAll(PsxExeFile.Open(titleExePath), titleExePath, Table));
}
