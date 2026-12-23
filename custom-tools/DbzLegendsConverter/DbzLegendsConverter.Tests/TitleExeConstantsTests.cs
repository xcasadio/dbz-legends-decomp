using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class TitleExeConstantsTests
{
    // The values of the C# port, DbzLegendsRemaster/TITLE_EXE/TitleScreenTask.cs (UpdateTitleScreen), main and
    // FrameLoop.cs. The port writes some halfwords as two bytes: r0 = 0x80, g0 = 2 is the offset 0x280.
    public static TheoryData<string, int> PortValues => new()
    {
        { nameof(TitleExeConstants.BandBrightness), 0x60 },       // p.r0 = 0x60
        { nameof(TitleExeConstants.SlideStartOffset), 0x280 },    // p_02.b0 = 0x80; p_02.code = 2
        { nameof(TitleExeConstants.BandStartX), 0x140 },          // p_02.x0 = 0x140
        { nameof(TitleExeConstants.FadeInTarget), 0x80 },         // if (uVar4 == 0x80)
        { nameof(TitleExeConstants.FadeInStep), 8 },              // p_02.u2 + 8
        { nameof(TitleExeConstants.BandSlideStep), -0x50 },       // p_02.x0 + -0x50
        { nameof(TitleExeConstants.SlideStep), -0xa0 },           // ReadHalf(6) - 0xa0
        { nameof(TitleExeConstants.StartButtonMask), 0x800 },     // & 0x800
        { nameof(TitleExeConstants.IdleLimitFrames), 0x191 },     // < 0x191
        { nameof(TitleExeConstants.BlinkPeriodMask), 7 },         // (uVar11 & 7) == 0
        { nameof(TitleExeConstants.FadeOutStepByte), 0xf8 },      // p_02.u2 + 0xf8
        { nameof(TitleExeConstants.PressStartXBias), -0x50 },     // uVar1 - 0x50
        { nameof(TitleExeConstants.LogoXBias), -0x50 },           // -0x50 - uVar2
        { nameof(TitleExeConstants.CopyrightXBias), -0x50 },      // uVar3 - 0x50
        { nameof(TitleExeConstants.BandWidth), 0x140 },           // 0x140 - sVar6
        { nameof(TitleExeConstants.UpperBandBottom), 0x58 },      // p.y2 = 0x58
        { nameof(TitleExeConstants.LowerBandBottom), 0xf0 },      // p_00.y2 = 0xf0
        { nameof(TitleExeConstants.LowerBandTop), 0xbc },         // p_00.y0 = 0xbc
        { nameof(TitleExeConstants.BackgroundLeftX), -0x50 },     // (short)0xffffffb0
        { nameof(TitleExeConstants.BackgroundRightX), 0x1b0 },    // 0x1b0
        { nameof(TitleExeConstants.LocalOriginOffset), 0xff80 },  // SpriteRenderer.cs: ReadU8(param_1 + 2) + 0xff80
        { nameof(TitleExeConstants.ScreenOffsetX), 0xa8 },        // SetupGeometry(0xa8, ...
        { nameof(TitleExeConstants.ScreenOffsetY), 0x80 },        // SetupGeometry(0xa8, 0x80, ...
        { nameof(TitleExeConstants.FrameVSyncInterval), 3 },      // VSync(3)
        { nameof(TitleExeConstants.DisplayWidth), 0x140 },        // SetDefDispEnv(..., 0x140, 0xf0)
        { nameof(TitleExeConstants.DisplayHeight), 0xf0 },        // SetDefDispEnv(..., 0x140, 0xf0)
    };

    [Theory]
    [MemberData(nameof(PortValues))]
    public void Each_constant_read_from_TITLE_EXE_matches_the_port(string name, int expected)
    {
        TitleExeConstants constants = TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));

        Assert.Equal(expected, constants.Get(name));
    }

    [Fact]
    public void The_table_and_the_port_values_cover_the_same_constants()
    {
        var portNames = PortValues.Select(row => (string)row[0]).ToHashSet();

        Assert.Equal(portNames, TitleExeConstants.Table.Select(c => c.Name).ToHashSet());
        Assert.Equal(TitleExeConstants.Table.Count, TitleExeConstants.Table.Select(c => c.Address).Distinct().Count());
    }

    // The disassembly text copied from Ghidra must agree with the value read, so the table does not carry a stale comment.
    [Fact]
    public void Each_disassembly_immediate_matches_the_value_read()
    {
        TitleExeConstants constants = TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));

        foreach (TitleExeConstant constant in TitleExeConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            bool negative = immediate.StartsWith('-');
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(negative ? -value : value, constants.Get(constant.Name));
        }
    }

    [Fact]
    public void The_derived_values_are_the_per_frame_steps()
    {
        TitleExeConstants constants = TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));

        Assert.Equal(-8, constants.FadeOutStep);
        Assert.Equal(8, constants.BlinkPeriodFrames);
        Assert.Equal(128, constants.LocalOriginBias);
    }

    // 59.826 Hz / VSync(3): the title screen runs at about 19.94 frames per second.
    [Fact]
    public void The_frame_rate_is_the_NTSC_refresh_rate_over_the_VSync_interval()
    {
        TitleExeConstants constants = TitleExeConstants.Read(GameData.File(ConverterInputs.TitleExe));

        Assert.Equal(19.942, constants.FramesPerSecond, 3);
        Assert.Equal(3 / 59.826, constants.SecondsPerFrame, 9);
    }

    [Fact]
    public void A_different_instruction_is_refused_with_constant_address_and_bytes()
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.TitleExe));
        // IdleLimitFrames, slti v0,v0,0x191 @ 0x800221B0: file offset 0x800 + 0x800221B0 - 0x80020000 = 0x29B0.
        // Turning slti (0x28) into addiu (0x24) keeps the immediate and changes the instruction.
        Assert.Equal(0x28, file[0x29B3]);
        file[0x29B3] = 0x24;
        string modified = Path.Combine(Path.GetTempPath(), $"TITLE-modified-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => TitleExeConstants.Read(modified));

            Assert.Contains("'IdleLimitFrames'", exception.Message);
            Assert.Contains("0x800221B0", exception.Message);
            Assert.Contains("expected 'slti v0,v0,0x191', bytes ?? ?? 42 28", exception.Message);
            Assert.Contains("found bytes 91 01 42 24", exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }

    [Fact]
    public void A_file_that_is_not_a_PSX_executable_is_refused()
    {
        string notExe = Path.Combine(Path.GetTempPath(), $"TITLE-not-exe-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(notExe, new byte[0x1000]);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => TitleExeConstants.Read(notExe));
            Assert.Contains("is not a PS-X EXE", exception.Message);
        }
        finally
        {
            File.Delete(notExe);
        }
    }
}
