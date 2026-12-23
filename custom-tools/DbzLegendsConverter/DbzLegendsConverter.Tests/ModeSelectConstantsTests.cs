using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class ModeSelectConstantsTests : IDisposable
{
    // The values of the C# port, DbzLegendsRemaster/SELECT_EXE: MenuIntro.cs (BuildModeMenuScreen), ModeMenu.cs (RunModeMenu).
    public static TheoryData<string, int> PortValues => new()
    {
        { "wall.startX", -0xb3 },
        { "wall.spacing", 0x3b },
        { "wall.aboveY", -0x168 },
        { "wall.belowY", 0x78 },
        { "wall.first", 0x3c },
        { "wall.end", 0x42 },
        { "wall.downStep", 0x8 },
        { "wall.upStep", -0x8 },
        { "wall.y", -0x78 },
        { "wall.right0X", -0x3d },
        { "wall.right1X", -0x2 },
        { "wall.right2X", 0x39 },
        { "wall.right3X", 0x74 },
        { "wall.right4X", 0xaf },
        { "wall.left0X", -0xb3 },
        { "wall.left1X", -0xee },
        { "wall.rightStep", -0xf },
        { "wall.rightLastStep", -0xe },
        { "wall.leftStep", 0xf },
        { "wall.leftLastStep", 0xe },
        { "sheet.tpage", 0xa },
        { "sheet.clutX", 0x170 },
        { "sheet.clutY", 0x1fa },
        { "row.startX", 0xa0 },
        { "row.width", 0x90 },
        { "row.height", 0x18 },
        { "row.dimmed", 0x40 },
        { "row0.y", -0x30 },
        { "row1.y", -0x10 },
        { "row2.y", 0x10 },
        { "campaign.v", 0x28 },
        { "versus.v", 0x40 },
        { "options.v", 0x70 },
        { "plate.v", 0xd0 },
        { "plate.width", 0x90 },
        { "plate.height", 0x18 },
        { "plate.level", 0x40 },
        { "plate.last", 0x2 },
        { "plate.shiftX", 4 },
        { "plate.shiftX2", 2 },
        { "plate.shiftY", 5 },
        { "plate.baseX", 0x10 },
        { "plate.firstY", -0x50 },
        { "title.startX", -0x150 },
        { "title.y", -0x6c },
        { "title.width", 0xb0 },
        { "title.height", 0x28 },
        { "titleCopy.0x", -0x6e },
        { "titleCopy.1x", -0x87 },
        { "titleCopy.2x", -0xa0 },
        { "portrait.tpage", 0x1a },
        { "portrait.x", 0x40 },
        { "portrait.startY", -0xc0 },
        { "portrait.width", 0x50 },
        { "portrait.height", 0x30 },
        { "portrait.attributeHigh", 0x100 },
        { "campaign.portraitClutY", 0x1f5 },
        { "versus.portraitV", 0x90 },
        { "versus.portraitClutY", 0x1fd },
        { "options.portraitU", 0x50 },
        { "options.portraitClutY", 0x1fe },
        { "panel.tpage", 0xe },
        { "panel.x", 0x28 },
        { "panel.startY", -0xd8 },
        { "panel.u", 0x48 },
        { "panel.v", 0x30 },
        { "panel.width", 0x7d },
        { "panel.height", 0x60 },
        { "panel.clutX", 0x100 },
        { "panel.clutY", 0x1f0 },
        { "panelCopy.0y", -0x48 },
        { "panelCopy.1y", -0x60 },
        { "panelCopy.2y", -0x78 },
        { "logo.startScale", 0x4000 },
        { "row.moveAbove", -0x87 },
        { "title.moveBelow", -0x50 },
        { "title.longStep", 0xc },
        { "title.step", 0x4 },
        { "row.longStep", -0x10 },
        { "row.step", -0x4 },
        { "panel.moveBelow", -0x30 },
        { "panel.longStep", 0x8 },
        { "panel.step", 0x4 },
        { "logo.longStep", 0x10 },
        { "logo.step", 0x8 },
        { "logo.endScale", 0x1001 },
        { "logo.copyCount", 0xa },
        { "logo.longShrink.lo", 0x47ae },
        { "logo.longShrink.lo2", 0x147b },
        { "logo.longShrink.hi", 0x4074 },
        { "logo.longShrink.hi2", 0x82e1 },
        { "logo.shrink.hi", 0x407e },
        { "logo.shrink.hi2", 0xb800 },
        { "flash.tpage", 0x17 },
        { "flash.x", -0xa0 },
        { "flash.y", -0x78 },
        { "flash.u", 0x40 },
        { "flash.v", 0xbd },
        { "flash.width", 0x50 },
        { "flash.height", 0x32 },
        { "flash.clutX", 0x100 },
        { "flash.clutY", 0x1f2 },
        { "flash.scaleX", 0x4000 },
        { "flash.scaleY", 0x6000 },
        { "flash.attributeHigh", 0x100 },
        { "flash.level0", 0x80 },
        { "flash.level1", 0x60 },
        { "flash.level2", 0x40 },
        { "flash.level3", 0x20 },
        { "ball.tpage", 0x1d },
        { "ball.pivot", 0x23 },
        { "ball.clutY", 0x1f4 },
        { "ball.attributeHigh", 0x100 },
        { "ball.v", 0x78 },
        { "ball.width", 0x47 },
        { "ball.height", 0x46 },
        { "ball.count", 0x7 },
        { "star.u", 0x4b },
        { "star.width", 0x9 },
        { "star.height", 0x8 },
        { "star.pivot", 0x4 },
        { "orbit.startRadius", 0xfa },
        { "orbit.radiusStep", -0x1 },
        { "orbit.angleStep", 0x2 },
        { "orbit.angleCount", 0x168 },
        { "orbit.sineScale.hi", 0x40b0 },
        { "orbit.longAxis.lo", 0x3333 },
        { "orbit.longAxis.lo2", 0x3333 },
        { "orbit.longAxis.hi", 0x3ff3 },
        { "orbit.longAxis.hi2", 0x3333 },
        { "orbit.shortAxis.lo", 0x9999 },
        { "orbit.shortAxis.lo2", 0x999a },
        { "orbit.shortAxis.hi", 0x3fe9 },
        { "orbit.shortAxis.hi2", 0x9999 },
        { "orbit.wideLimit.hi", 0xc070 },
        { "orbit.wideLimit.hi2", 0x4000 },
        { "orbit.tallLimit.hi", 0xc073 },
        { "orbit.tallLimit.hi2", 0x8000 },
        { "orbit.wideRadius", 0x104 },
        { "orbit.tallRadius", 0x138 },
        { "row.selected", 0x80 },
        { "input.repeatDelay", 0xd },
        { "input.repeatDivisor.hi", 0x6666 },
        { "input.repeatDivisor.lo", 0x6667 },
        { "input.submitMask", 0x20 },
        { "leave.titleStep", -0x4 },
        { "leave.rowStep", -0x8 },
        { "leave.panelStep", 0x4 },
        { "return.titleStep", 0x4 },
        { "return.rowStep", 0x8 },
        { "return.panelStep", -0x4 },
        { "star.1.0.x", -0xa },
        { "star.1.1.x", 0xa },
        { "star.2.0.x", -0xa },
        { "star.2.0.y", 0xa },
        { "star.2.1.x", 0xa },
        { "star.2.1.y", 0xa },
        { "star.2.2.y", -0xa },
        { "star.3.0.x", -0xe },
        { "star.3.0.y", -0x8 },
        { "star.3.1.x", 0x9 },
        { "star.3.1.y", -0x9 },
        { "star.3.2.x", -0xf },
        { "star.3.2.y", 0xc },
        { "star.3.3.x", 0xa },
        { "star.3.3.y", 0xc },
        { "star.4.0.x", -0x2 },
        { "star.4.0.y", -0xe },
        { "star.4.1.x", 0xf },
        { "star.4.1.y", -0x4 },
        { "star.4.2.x", -0xc },
        { "star.4.2.y", 0xf },
        { "star.4.3.x", 0x9 },
        { "star.4.3.y", 0xe },
        { "star.4.4.x", -0x12 },
        { "star.4.4.y", -0x2 },
        { "star.5.0.x", -0x2 },
        { "star.5.0.y", -0xe },
        { "star.5.1.x", 0xf },
        { "star.5.1.y", -0x4 },
        { "star.5.2.x", -0xc },
        { "star.5.2.y", 0xf },
        { "star.5.3.x", 0x9 },
        { "star.5.3.y", 0xe },
        { "star.5.4.x", -0x2 },
        { "star.5.4.y", 0x1 },
        { "star.5.5.x", -0x12 },
        { "star.5.5.y", -0x2 },
        { "star.6.0.x", -0x2 },
        { "star.6.0.y", -0x10 },
        { "star.6.1.x", 0xe },
        { "star.6.1.y", -0x8 },
        { "star.6.2.x", -0x11 },
        { "star.6.2.y", 0xa },
        { "star.6.3.x", 0xe },
        { "star.6.3.y", 0xa },
        { "star.6.4.x", -0x2 },
        { "star.6.4.y", 0x1 },
        { "star.6.5.x", -0x11 },
        { "star.6.5.y", -0x6 },
        { "star.6.6.x", -0x1 },
        { "star.6.6.y", 0x12 },
    };

    private readonly string _modified = Path.Combine(Path.GetTempPath(), $"dbz-select-{Guid.NewGuid():N}.exe");

    public void Dispose() => File.Delete(_modified);

    private static ModeSelectConstants Read() => ModeSelectConstants.Read(GameData.File("SELECT.EXE"));

    [Theory]
    [MemberData(nameof(PortValues))]
    public void Each_constant_read_from_SELECT_EXE_matches_the_port(string name, int expected)
    {
        Assert.Equal(expected, Read().Get(name));
    }

    [Fact]
    public void The_table_and_the_port_values_cover_the_same_constants()
    {
        Assert.Equal(PortValues.Select(row => (string)row[0]), ModeSelectConstants.Table.Select(constant => constant.Name));
    }

    [Fact]
    public void Each_changed_instruction_is_refused_by_name()
    {
        byte[] original = File.ReadAllBytes(GameData.File("SELECT.EXE"));
        foreach (ExeConstant constant in ModeSelectConstants.Table)
        {
            byte[] file = (byte[])original.Clone();
            file[(int)(constant.Address - 0x80020000) + 0x800 + 3] ^= 0x80;

            var exception = Assert.Throws<InvalidDataException>(
                () => PsxExecutable.FromBytes(file, "SELECT.EXE").ReadConstants(new[] { constant }));
            Assert.Contains($"'{constant.Name}' at 0x{constant.Address:X8}", exception.Message);
        }
    }

    // The upper half of a shift does not tell it from another instruction on the same registers.
    [Fact]
    public void Another_instruction_than_a_shift_is_refused()
    {
        ExeConstant shift = ModeSelectConstants.Table.Single(constant => constant.Name == "plate.shiftX");
        byte[] file = File.ReadAllBytes(GameData.File("SELECT.EXE"));
        file[(int)(shift.Address - 0x80020000) + 0x800] ^= 0x02; // srl

        Assert.Contains("plate.shiftX", Assert.Throws<InvalidDataException>(
            () => PsxExecutable.FromBytes(file, "SELECT.EXE").ReadConstants(new[] { shift })).Message);
    }

    [Fact]
    public void Each_disassembly_immediate_matches_the_value_read()
    {
        ModeSelectConstants constants = Read();
        foreach (ExeConstant constant in ModeSelectConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            bool negative = immediate.StartsWith('-');
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(negative ? -value : value, constants.Get(constant.Name));
        }
    }

    [Fact]
    public void The_tables_and_the_doubles_are_those_of_the_port()
    {
        ModeSelectConstants constants = Read();

        Assert.Equal(new[] { 0, 50, 100, 150, 200, 250, 300 }, constants.StartAngles);
        Assert.Equal(28, constants.StarV.Count);
        Assert.Equal(new[] { 0x8b, 0x8b, 0x8b, 0x9b, 0xab, 0x9b }, constants.StarV.Take(6));
        Assert.Equal((0, 0), constants.StarOffset(0, 0));
        Assert.Equal((0, -10), constants.StarOffset(2, 2));
        Assert.Equal((-1, 18), constants.StarOffset(6, 6));
        Assert.Equal((71, 4095), (constants.Sine(1), constants.Cosine(0)));
        Assert.Equal(1.2, constants.GetDouble("orbit.longAxis"));
        Assert.Equal(0.8, constants.GetDouble("orbit.shortAxis"));
        Assert.Equal(4096, constants.GetDouble("orbit.sineScale"));
        Assert.Equal((-260, -312), (constants.GetDouble("orbit.wideLimit"), constants.GetDouble("orbit.tallLimit")));
        Assert.Equal((328.18, 491.5), (constants.GetDouble("logo.longShrink"), constants.GetDouble("logo.shrink")));
    }

    [Fact]
    public void Another_table_of_sines_is_refused()
    {
        byte[] exe = File.ReadAllBytes(GameData.File("SELECT.EXE"));
        exe[(int)(ModeSelectConstants.SineTableAddress - 0x80020000) + 0x800] = 1;
        File.WriteAllBytes(_modified, exe);

        Assert.Contains("sines", Assert.Throws<InvalidDataException>(() => ModeSelectConstants.Read(_modified)).Message);
    }
}
