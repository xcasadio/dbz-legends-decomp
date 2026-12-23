using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class BootExeConstantsTests
{
    private const string BootExe = "SLPS_003.55";

    // DbzLegendsRemaster/SLPS_003_55/SLPS_003_55_exe.cs, FUN_8002165c.
    public static TheoryData<string, int> PortValues => new()
    {
        { "mask.0", 0x20 },
        { "mask.1", 0x80 },
        { "mask.2", 0x10 },
        { "mask.3", 0x40 },
        { "mask.4", 0x2000 },
        { "mask.5", 0x8000 },
        { "mask.6", 0x1000 },
        { "mask.7", 0x4000 },
        { "mask.8", 0x100 },
        { "mask.9", 0x800 },
        { "mask.10", 0x8 },
        { "mask.11", 0x2 },
        { "mask.12", 0x4 },
        { "mask.13", 0x1 },
    };

    [Theory]
    [MemberData(nameof(PortValues))]
    public void Each_constant_read_from_SLPS_003_55_matches_the_port(string name, int expected)
    {
        Assert.Equal(expected, BootExeConstants.Read(GameData.File(BootExe)).Get(name));
    }

    [Fact]
    public void The_table_and_the_port_values_cover_the_same_constants()
    {
        Assert.Equal(PortValues.Select(row => (string)row[0]), BootExeConstants.Table.Select(constant => constant.Name));
    }

    // The eleven rows of the button screen, top to bottom, by the row of their image in the sheet
    // (docs/OPTIONS_AND_SAVE_STUDY.md, 2.3). The sheet lists 間合, 追尾, 遠距離攻撃, 防御, 近距離攻撃, 目標セレクト(正),
    // 気溜め, 目標セレクト(逆), PCセレクト(正), PCセレクト(逆), 画面切り換え.
    [Fact]
    public void The_default_buttons_show_the_actions_of_the_original_screen()
    {
        BootExeConstants boot = BootExeConstants.Read(GameData.File(BootExe));
        SelectExeConstants select = SelectExeConstants.Read(GameData.File("SELECT.EXE"));

        Assert.Equal(
            new[] { 1, 0, 4, 2, 6, 3, 8, 9, 5, 7, 10 },
            select.ButtonOrder.Select(button => select.ActionRowByMask[boot.ButtonMasks[button]]));
    }

    [Theory]
    [InlineData(0x80021704, "difficulty")]
    [InlineData(0x8002170C, "audio output")]
    [InlineData(0x80021714, "button mask 0")]
    [InlineData(0x800217EC, "button mask 27")]
    [InlineData(0x8002166C, "'mask.0'")]
    public void A_changed_instruction_is_refused_by_name(uint address, string name)
    {
        byte[] file = File.ReadAllBytes(GameData.File(BootExe));
        uint textAddress = BitConverter.ToUInt32(file, 0x18);
        file[(int)(address - textAddress) + 0x800 + 2] ^= 0x01;
        string modified = Path.Combine(Path.GetTempPath(), $"SLPS-modified-{Guid.NewGuid():N}.55");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => BootExeConstants.Read(modified));
            Assert.Contains(name, exception.Message);
            Assert.Contains($"0x{address:X8}", exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
