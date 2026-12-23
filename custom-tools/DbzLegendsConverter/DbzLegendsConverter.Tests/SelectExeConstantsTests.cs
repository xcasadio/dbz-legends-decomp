using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using PsxTools;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class SelectExeConstantsTests
{
    // The values of the C# port, DbzLegendsRemaster/SELECT_EXE: OptionsScreen.cs, SELECT_EXE_exe.cs (RunOptionsScreen),
    // MenuIntro.cs, ButtonConfigScreen.cs, MemoryCard.cs (ShowCardMessage) and OverlayExit.cs (PadMaskToButtonIndex). The doubles are
    // written there in full, with their two words.
    public static TheoryData<string, int> PortValues => new()
    {
        { "display.width", 0x140 },
        { "display.height", 0xf0 },
        { "menu.tpage", 0xe },
        { "menu.height", 0xf0 },
        { "menu.clutX", 0x100 },
        { "menu.clutY", 0x1f0 },
        { "menu.attributeHigh", 0x100 },
        { "band.u", 0x9 },
        { "band.width", 0x3b },
        { "band.x", -0x78 },
        { "logo.startX", -0x29 },
        { "logo.startY", -0x59 },
        { "logo.u", 0x48 },
        { "logo.v", 0x7 },
        { "logo.width", 0xa0 },
        { "logo.height", 0x28 },
        { "logo.pivotX", 0x9f },
        { "logo.pivotY", 0x27 },
        { "logo.endX", 0x9f },
        { "background.leftTPage", 0x10 },
        { "background.rightTPage", 0x12 },
        { "background.leftX", -0xa0 },
        { "background.rightX", 0x60 },
        { "background.y", -0x78 },
        { "background.width", 0x100 },
        { "background.height", 0xf0 },
        { "background.clutY", 0x1f0 },
        { "background.attributeHigh", 0x100 },
        { "sheet.tpage", 0xb },
        { "sheet.rowHeight", 0x10 },
        { "sheet.clutX", 0x170 },
        { "sheet.clutY", 0x1fb },
        { "title.x", -0x3c },
        { "title.width", 0x88 },
        { "title.height", 0x20 },
        { "title.pivotX", 0x44 },
        { "title.pivotY", 0x10 },
        { "label.x", -0x58 },
        { "label.u", 0x70 },
        { "label.width", 0x50 },
        { "label.pivotX", 0x28 },
        { "label.pivotY", 0x8 },
        { "label.dimmed", 0x40 },
        { "label.selected", 0x80 },
        { "label.musicV", 0x60 },
        { "label.difficultyV", 0x70 },
        { "label.buttonsV", 0x80 },
        { "label.saveLoadV", 0x90 },
        { "musicValue.y", -0x38 },
        { "musicValue.width", 0x58 },
        { "stereo.startX", -0xd0 },
        { "stereo.v", 0xd0 },
        { "mono.startX", -0x74 },
        { "mono.v", 0xe0 },
        { "difficultyValue.y", -0x18 },
        { "difficultyValue.u", 0x70 },
        { "normal.startX", -0xd0 },
        { "normal.v", 0x30 },
        { "normal.width", 0x40 },
        { "super.startX", -0x8c },
        { "super.v", 0x40 },
        { "super.width", 0x38 },
        { "potara.startX", -0x50 },
        { "potara.v", 0x50 },
        { "potara.width", 0x38 },
        { "playerValue.y", 0x8 },
        { "playerValue.u", 0xc0 },
        { "playerValue.width", 0x38 },
        { "player1.startX", -0xd0 },
        { "player1.v", 0x60 },
        { "player2.startX", -0x94 },
        { "player2.v", 0x70 },
        { "saveLoadValue.y", 0x28 },
        { "saveLoadValue.u", 0x88 },
        { "saveLoadValue.width", 0x38 },
        { "save.startX", -0xd0 },
        { "load.startX", -0x94 },
        { "load.v", 0x10 },
        { "musicChoice.u", 0x58 },
        { "musicChoice.width", 0x50 },
        { "stereoChoice.v", 0xd0 },
        { "monoChoice.v", 0xe0 },
        { "difficultyChoice.v", 0x30 },
        { "playerChoice.v", 0xf0 },
        { "playerChoice.width", 0x20 },
        { "saveLoadChoice.u", 0xc0 },
        { "saveLoadChoice.width", 0x38 },
        { "stereoChoice.x", -0x20 },
        { "monoChoice.x", 0x3c },
        { "player1Choice.x", -0x20 },
        { "player2Choice.x", 0x1c },
        { "saveChoice.x", -0x28 },
        { "loadChoice.x", 0x14 },
        { "entrance.counterStep", 0x4 },
        { "entrance.riseEnd", 0x29 },
        { "entrance.end", 0x80 },
        { "entrance.slideStep", 0x8 },
        { "rise.start.hi", 0x405e },
        { "rise.titlePivot.hi", 0x4030 },
        { "rise.labelPivot.hi", 0x4020 },
        { "rise.titleStep.lo", 0x6666 },
        { "rise.titleStep.lo2", 0x6666 },
        { "rise.titleStep.hi", 0x4036 },
        { "rise.titleStep.hi2", 0x6666 },
        { "rise.musicStep.lo", 0x9999 },
        { "rise.musicStep.lo2", 0x999a },
        { "rise.musicStep.hi", 0x4031 },
        { "rise.musicStep.hi2", 0x9999 },
        { "rise.difficultyStep.lo", 0xcccc },
        { "rise.difficultyStep.lo2", 0xcccd },
        { "rise.difficultyStep.hi", 0x402c },
        { "rise.difficultyStep.hi2", 0xcccc },
        { "rise.buttonsStep.lo", 0x6666 },
        { "rise.buttonsStep.lo2", 0x6666 },
        { "rise.buttonsStep.hi", 0x4026 },
        { "rise.buttonsStep.hi2", 0x6666 },
        { "entrance.showFrom", -0x80 },
        { "entrance.scaleStart", 0xe66 },
        { "exit.counterStart", 0x80 },
        { "exit.counterStep", -0x4 },
        { "exit.fallBelow", 0x28 },
        { "exit.slideStep", -0x8 },
        { "exit.hideBelow", -0x7f },
        { "exit.scaleStart", 0xe66 },
        { "fall.titleStart.hi", 0x405e },
        { "fall.titlePivot.hi", 0x4030 },
        { "fall.labelStart.hi", 0xc061 },
        { "fall.labelPivot.hi", 0x4020 },
        { "fall.titleStep.lo", 0x6666 },
        { "fall.titleStep.lo2", 0x6666 },
        { "fall.titleStep.hi", 0x4036 },
        { "fall.titleStep.hi2", 0x6666 },
        { "fall.musicStep.hi", 0x4020 },
        { "fall.difficultyStep.lo", 0x6666 },
        { "fall.difficultyStep.lo2", 0x6666 },
        { "fall.difficultyStep.hi", 0x4026 },
        { "fall.difficultyStep.hi2", 0x6666 },
        { "fall.buttonsStep.lo", 0x70a3 },
        { "fall.buttonsStep.lo2", 0xd70a },
        { "fall.buttonsStep.hi", 0x3ff7 },
        { "fall.buttonsStep.hi2", 0xa3d },
        { "fall.saveLoadStep.lo", 0xc28f },
        { "fall.saveLoadStep.lo2", 0x5c29 },
        { "fall.saveLoadStep.hi", 0x3ffc },
        { "fall.saveLoadStep.hi2", 0x28f5 },
        { "input.repeatDelay", 0xd },
        { "input.repeatDivisor.hi", 0x6666 },
        { "input.repeatDivisor.lo", 0x6667 },
        { "input.submitMask", 0x20 },
        { "input.cancelMask", 0x40 },
        { "buttonRow.x", -0x11 },
        { "buttonRow.width", 0x70 },
        { "buttonRow.pivotX", 0x6f },
        { "buttonRow.pivotY", 0x8 },
        { "buttonRow.firstActionV", 0x20 },
        { "buttonRow.firstY", -0x54 },
        { "buttonRow.spacing", 0x11 },
        { "buttonRow.offsetY.hi", 0x4020 },
        { "buttonHeader.y", -0x60 },
        { "buttonPlayer.x", 0x34 },
        { "buttonPlayer.y", -0x20 },
        { "buttonPlayer.u", 0xc0 },
        { "buttonPlayer.firstV", 0x60 },
        { "buttonPlayer.width", 0x38 },
        { "gamepad.tpage", 0x1d },
        { "gamepad.x", 0x50 },
        { "gamepad.y", 0x18 },
        { "gamepad.v", 0x28 },
        { "gamepad.width", 0x80 },
        { "gamepad.height", 0x50 },
        { "gamepad.clutX", 0x100 },
        { "gamepad.clutY", 0x1f1 },
        { "gamepad.pivotX", 0x40 },
        { "gamepad.pivotY", 0x28 },
        { "gamepad.attributeHigh", 0x100 },
        { "leader.startX", -0x80 },
        { "leader.elbowX", -0x10 },
        { "leader.firstY", -0x44 },
        { "actionMask.4", 0x20 },
        { "actionMask.8", 0x4 },
        { "actionMask.9", 0x1 },
        { "actionMask.7", 0x2 },
        { "actionMask.5", 0x8 },
        { "actionMask.6", 0x10 },
        { "actionMask.10", 0x100 },
        { "actionMask.3", 0x40 },
        { "actionMask.2", 0x80 },
        { "actionMask.1", 0x1000 },
        { "actionMask.0", 0x4000 },
        { "actionRow.1", 0x1 },
        { "actionRow.4", 0x4 },
        { "actionRow.2", 0x2 },
        { "actionRow.6", 0x6 },
        { "actionRow.3", 0x3 },
        { "actionRow.8", 0x8 },
        { "actionRow.9", 0x9 },
        { "actionRow.5", 0x5 },
        { "actionRow.7", 0x7 },
        { "actionRow.10", 0xa },
        { "message.tpage", 0x1f },
        { "message.height", 0x10 },
        { "message.clutX", 0x170 },
        { "message.clutY", 0x1f6 },
        { "message.vOffset", 0x80 },
        { "message.veilAttributeHigh", 0x4000 },
        { "busy.x", -0x30 },
        { "busy.y", -0xc },
        { "busy.loadingV", 0x10 },
        { "busy.loadingWidth", 0x50 },
        { "busy.savingWidth", 0x50 },
        { "noFile.0.x", -0x50 },
        { "noFile.0.y", -0x14 },
        { "noFile.0.width", 0xa8 },
        { "noFile.0.u", 0x50 },
        { "noFile.1.x", -0x2c },
        { "noFile.1.y", -0x4 },
        { "noFile.1.v", 0x10 },
        { "noFile.1.width", 0x58 },
        { "noFile.2.x", -0x40 },
        { "noFile.2.y", 0x14 },
        { "noFile.2.u", 0x58 },
        { "noFile.2.v", 0x20 },
        { "noFile.2.width", 0x88 },
        { "failed.0.x", -0x40 },
        { "failed.0.y", -0x14 },
        { "failed.0.loadingV", 0x10 },
        { "failed.0.width", 0x38 },
        { "failed.1.x", -0x8 },
        { "failed.1.y", -0x14 },
        { "failed.1.v", 0x30 },
        { "failed.2.x", -0x28 },
        { "failed.2.y", -0x4 },
        { "failed.2.u", 0x38 },
        { "failed.2.width", 0x40 },
        { "failed.3.x", -0x40 },
        { "failed.3.y", 0x14 },
        { "failed.3.u", 0x58 },
        { "failed.3.v", 0x20 },
        { "failed.3.width", 0x88 },
        { "line.bright", 0xff },
        { "line.dark", 0x80 },
        { "buttonBuild.moveFrom", 0x28 },
        { "buttonBuild.end", 0x5b },
        { "buttonBuild.step", 0x2 },
        { "buttonBuild.extraStep", 0x2 },
        { "buttonBuild.headerStep", -0x9 },
        { "buttonBuild.titleEnd.hi", 0x405e },
        { "buttonBuild.titlePivot.hi", 0x4030 },
        { "buttonBuild.labelEnd.hi", 0xc061 },
        { "buttonBuild.labelPivot.hi", 0x4020 },
        { "gamepad.scaleStart", 0x88 },
        { "gamepad.scaleBelow", 0x1000 },
        { "gamepad.scaleStep", 0x7e },
        { "gamepad.turnStep", 0x574e },
        { "buttonLeave.start", 0x5a },
        { "buttonLeave.moveFrom", 0x28 },
        { "buttonLeave.step", -0x2 },
        { "buttonLeave.extraStep", -0x2 },
        { "buttonLeave.headerStep", 0x9 },
        { "buttonLeave.scaleStep", -0x7e },
        { "swap.step", 0x18 },
        { "swap.frames", 0xf },
    };

    private static SelectExeConstants Read() => SelectExeConstants.Read(GameData.File("SELECT.EXE"));

    [Theory]
    [MemberData(nameof(PortValues))]
    public void Each_constant_read_from_SELECT_EXE_matches_the_port(string name, int expected)
    {
        Assert.Equal(expected, Read().Get(name));
    }

    [Fact]
    public void The_table_and_the_port_values_cover_the_same_constants()
    {
        Assert.Equal(PortValues.Select(row => (string)row[0]), SelectExeConstants.Table.Select(constant => constant.Name));
    }

    // Changing the opcode of any instruction of the table must stop the read, and name the constant.
    [Fact]
    public void Each_changed_instruction_is_refused_by_name()
    {
        byte[] original = File.ReadAllBytes(GameData.File("SELECT.EXE"));
        foreach (ExeConstant constant in SelectExeConstants.Table)
        {
            byte[] file = (byte[])original.Clone();
            file[(int)(constant.Address - 0x80020000) + 0x800 + 3] ^= 0x80;

            var exception = Assert.Throws<InvalidDataException>(
                () => PsxExecutable.FromBytes(file, "SELECT.EXE").ReadConstants(new[] { constant }));
            Assert.Contains($"'{constant.Name}' at 0x{constant.Address:X8}", exception.Message);
        }
    }

    [Fact]
    public void Each_disassembly_immediate_matches_the_value_read()
    {
        SelectExeConstants constants = Read();
        foreach (ExeConstant constant in SelectExeConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            bool negative = immediate.StartsWith('-');
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(negative ? -value : value, constants.Get(constant.Name));
        }
    }

    // docs/OPTIONS_AND_SAVE_STUDY.md, 1.5.
    [Fact]
    public void The_entrance_ends_where_the_study_says()
    {
        SelectExeConstants constants = Read();

        Assert.Equal(11, constants.RiseStepCount);
        Assert.Equal(168, constants.SlideDistance);
        Assert.Equal(-88, constants.TitleY);
        Assert.Equal(new[] { -48, -16, 16, 48 }, constants.LabelY);
    }

    [Fact]
    public void The_tables_are_those_of_the_port()
    {
        SelectExeConstants constants = Read();

        Assert.Equal(new[] { -40, 28, 93 }, constants.DifficultyChoiceX);
        Assert.Equal(new[] { 176, 168, 168 }, constants.DifficultyChoiceU);
        Assert.Equal(new[] { 64, 56, 56 }, constants.DifficultyChoiceWidth);
        Assert.Equal(new[] { 6, 7, 0, 1, 2, 3, 12, 13, 10, 11, 8 }, constants.ButtonOrder);
        Assert.Equal(
            new[] { (40, 20), (40, 36), (133, 30), (102, 30), (120, 20), (118, 38), (40, -5), (40, -10), (120, -5), (120, -10), (68, 36) },
            constants.LeaderEnds);
        Assert.Equal(19, constants.LoadTable.Count);
    }

    // The line of a row runs under its image: the row's top is y - 8 and its height 16.
    [Fact]
    public void The_button_rows_sit_on_their_lines()
    {
        SelectExeConstants constants = Read();

        for (int row = 0; row < SelectExeConstants.ButtonRowCount; row++)
        {
            int bottom = constants.ButtonRowY(row) - constants.Get("buttonRow.pivotY") + constants.Get("sheet.rowHeight");
            Assert.Equal(constants.Get("leader.firstY") + row * constants.Get("buttonRow.spacing"), bottom);
        }
    }
}
