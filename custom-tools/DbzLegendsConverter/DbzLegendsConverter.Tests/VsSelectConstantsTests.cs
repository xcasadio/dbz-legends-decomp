using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public sealed class VsSelectConstantsTests : IDisposable
{
    // The values of the decompiled functions, FUN_8002a178 and RunVsTeamSelect (docs/VS_SELECT_STUDY.md, 1 and 2).
    public static TheoryData<string, int> StudyValues => new()
    {
        { "background.leftTPage", 0x15 },
        { "background.leftX", -0xa0 },
        { "background.y", -0x78 },
        { "background.leftWidth", 0x100 },
        { "background.height", 0xf0 },
        { "background.clutY", 0x1f2 },
        { "background.attributeHigh", 0x100 },
        { "background.rightTPage", 0x17 },
        { "background.rightX", 0x60 },
        { "background.rightWidth", 0x40 },
        { "title.tpage", 0xd },
        { "title.x", 0x8 },
        { "title.y", -0x4c },
        { "title.width", 0xe0 },
        { "title.height", 0x28 },
        { "title.clutX", 0x170 },
        { "title.clutY", 0x1fd },
        { "title.pivotX", 0x70 },
        { "title.pivotY", 0x14 },
        { "row.tpage", 0xd },
        { "row.x", 0x4 },
        { "row.width", 0x98 },
        { "row.height", 0x18 },
        { "row.clutX", 0x170 },
        { "row.startLevel", 0x3c },
        { "row.firstV", -0x48 },
        { "row.firstY", -0x14 },
        { "row.stepV", 0x18 },
        { "row.stepY", 0x1c },
        { "row.clutY", 0x1fd },
        { "row.pivotX", 0x4c },
        { "row.pivotY", 0xc },
        { "row.count", 0x3 },
        { "entrance.titleStep", -0x4 },
        { "entrance.rowStep", -0x8 },
        { "entrance.panelStep", 0x8 },
        { "entrance.widenUntil", 0x60 },
        { "entrance.widenStep", 0x200 },
        { "entrance.shrinkStep", -0x400 },
        { "entrance.step", 0x4 },
        { "entrance.end", 0x80 },
        { "sheet.tpage", 0xd },
        { "sheet.clutX", 0x170 },
        { "sheet.clutY", 0x1f9 },
        { "place.size", 0x30 },
        { "place.pivotY", 0x18 },
        { "panel.x", 0x8 },
        { "panel.row0Y", -0x30 },
        { "panel.v", 0x88 },
        { "panel.width", 0x100 },
        { "panel.height", 0x30 },
        { "panel.pivotX", 0x80 },
        { "plate.x", -0x78 },
        { "plate.row0Y", -0x28 },
        { "plate.width", 0x38 },
        { "plate.height", 0x20 },
        { "plate.row1Y", 0x10 },
        { "place.shiftX", 0x4 },
        { "place.left", -0x40 },
        { "place.shiftY", 0x3 },
        { "place.top", -0x18 },
        { "done.v", 0x58 },
        { "done.width", 0x38 },
        { "rows.shrinkStart", 0xe61 },
        { "rows.shrinkStep", -0x199 },
        { "panel.growCount", 0xa },
        { "panel.growStep", 0x199 },
        { "panel.endScale", 0x1000 },
        { "plate1P.u", 0x98 },
        { "plate1P.v", 0xb8 },
        { "plate2P.v", 0xd8 },
        { "plateCom.u", 0x69 },
        { "plateCom.v", 0x68 },
        { "plate.fadeStep", 0x8 },
        { "plate.fadeEnd", 0x80 },
        { "empty.u", 0x38 },
        { "empty.v", 0x58 },
        { "empty.clutX", 0x170 },
        { "empty.clutY", 0x1f9 },
        { "portrait.tpage", 0x1f },
        { "portrait.clutShiftX", 0x4 },
        { "portrait.lineDivisor.hi", 0x2492 },
        { "portrait.lineDivisor.lo", 0x4925 },
        { "portrait.clutX", 0x100 },
        { "portrait.clutY", 0x1fb },
        { "portrait.fadeShift", 0x4 },
        { "portrait.columns", 0x3 },
        { "portrait.fadeCount", 0x4 },
        { "done.fadeCount", 0x4 },
        { "column.count", 0x4 },
        { "level.dimmed", 0x40 },
        { "level.selected", 0x80 },
        { "input.repeatDelay", 0xd },
        { "input.repeatDivisor.hi", 0x6666 },
        { "input.repeatDivisor.lo", 0x6667 },
        { "input.submitMask", 0x20 },
        { "input.cancelMask", 0x40 },
        { "start.y", -0x18 },
        { "start.v", 0x28 },
        { "start.width", 0x100 },
        { "start.height", 0x30 },
        { "start.pivotX", 0x80 },
        { "start.clutY", 0x1ff },
        { "start.growStep", 0xcc },
        { "start.growCount", 0x15 },
        { "start.endScale", 0x1000 },
        { "orbit.startRadius", 260 },
        { "orbit.startScale", 12288 },
        { "orbit.ballCount", 7 },
        { "orbit.angleStep", 15 },
        { "orbit.radiusStep", -8 },
        { "orbit.scaleStep", -350 },
        { "orbit.endRadius", 21 },
        { "burst.angle2", 60 },
        { "burst.angle3", 120 },
        { "burst.angle4", 180 },
        { "burst.angle5", 240 },
        { "burst.angle6", 300 },
        { "burst.endScale", 22000 },
        { "burst.delayShift", 3 },
        { "burst.radiusStep", 12 },
        { "burst.ballCount", 7 },
        { "burst.growStep", 400 },
        { "burst.centreStart", 48 },
        { "burst.centreGrowStep", 400 },
    };

    private readonly string _modified = Path.Combine(Path.GetTempPath(), $"dbz-vs-select-{Guid.NewGuid():N}.exe");

    public void Dispose() => File.Delete(_modified);

    internal static VsSelectConstants Read() => VsSelectConstants.Read(GameData.File(ConverterInputs.SelectExe));

    [Theory]
    [MemberData(nameof(StudyValues))]
    public void Each_constant_read_from_SELECT_EXE_is_the_one_of_the_study(string name, int expected)
    {
        Assert.Equal(expected, Read().Get(name));
    }

    [Fact]
    public void The_table_and_the_study_values_cover_the_same_constants()
    {
        Assert.Equal(StudyValues.Select(row => (string)row[0]), VsSelectConstants.Table.Select(constant => constant.Name));
    }

    [Fact]
    public void Each_changed_instruction_is_refused_by_name()
    {
        byte[] original = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        foreach (ExeConstant constant in VsSelectConstants.Table)
        {
            byte[] file = (byte[])original.Clone();
            file[Offset(constant.Address) + 3] ^= 0x80;

            var exception = Assert.Throws<InvalidDataException>(
                () => PsxExecutable.FromBytes(file, "SELECT.EXE").ReadConstants(new[] { constant }));
            Assert.Contains($"'{constant.Name}' at 0x{constant.Address:X8}", exception.Message);
        }
    }

    [Fact]
    public void Each_disassembly_immediate_matches_the_value_read()
    {
        VsSelectConstants constants = Read();
        foreach (ExeConstant constant in VsSelectConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            bool negative = immediate.StartsWith('-');
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(negative ? -value : value, constants.Get(constant.Name));
        }
    }

    // The three fighters of VS.EXE the list leaves out have the face of another one (study, 3).
    [Fact]
    public void The_list_has_35_fighters_in_the_order_of_the_game()
    {
        VsSelectConstants constants = Read();

        Assert.Equal(new[]
        {
            1, 4, 14, 15, 9, 20, 25, 24, 22, 23, 21, 2, 26, 13, 10, 30, 31, 28, 29, 27, 5, 35, 36, 6, 8, 12, 37, 32, 18, 3, 7, 16, 33, 17, 34,
        }, constants.Fighters);
        Assert.Equal(new[] { 11, 19, 38 }, Enumerable.Range(1, VsSelectConstants.FighterCount).Except(constants.Fighters));
        Assert.Equal(new[] { 0, 3, 8, 9, 13, 16 }, constants.Portraits.Take(6));
        Assert.Equal(constants.Fighters.Count, constants.Portraits.Count);
    }

    [Theory]
    [InlineData(VsSelectConstants.FighterTableAddress, 4, "different fighters")]  // Twice the fighter 4.
    [InlineData(VsSelectConstants.FighterTableAddress, 39, "different fighters")]
    [InlineData(VsSelectConstants.FighterTableAddress, 0, "different fighters")]
    [InlineData(VsSelectConstants.PortraitTableAddress, 3, "its own image")]      // Twice the image 3.
    [InlineData(VsSelectConstants.PortraitTableAddress, 35, "its own image")]
    public void Another_list_is_refused(uint address, byte first, string message)
    {
        byte[] exe = File.ReadAllBytes(GameData.File(ConverterInputs.SelectExe));
        exe[Offset(address)] = first;
        File.WriteAllBytes(_modified, exe);

        Assert.Contains(message, Assert.Throws<InvalidDataException>(() => VsSelectConstants.Read(_modified)).Message);
    }

    private static int Offset(uint address) => (int)(address - 0x80020000) + 0x800;
}
