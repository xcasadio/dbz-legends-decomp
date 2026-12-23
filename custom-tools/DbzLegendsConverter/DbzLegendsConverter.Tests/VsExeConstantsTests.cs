using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class VsExeConstantsTests
{
    private const string VsExe = "VS.EXE";

    // The values of design.md (add-battle-arena-conversion).
    public static TheoryData<string, int> DesignValues => new()
    {
        { nameof(VsExeConstants.ProjectionCenterX), 160 },
        { nameof(VsExeConstants.ProjectionCenterY), 239 },
        { nameof(VsExeConstants.ProjectionDistance), 512 },
        { nameof(VsExeConstants.DisplayWidth), 320 },
        { nameof(VsExeConstants.DisplayHeight), 240 },
        { nameof(VsExeConstants.CameraTargetHeight), 352 },
        { nameof(VsExeConstants.CameraPitch), 256 },
        { nameof(VsExeConstants.CameraDistance), 1568 },
        { nameof(VsExeConstants.CameraYawStep), 6 },
        { nameof(VsExeConstants.GroundCellSize), 256 },
        { nameof(VsExeConstants.GroundCellLastTexel), 31 },
        { nameof(VsExeConstants.GroundEdge), -3072 },
        { nameof(VsExeConstants.GroundShadeDepthBase), 2048 },
        { nameof(VsExeConstants.GroundShadeMax), 255 },
        { nameof(VsExeConstants.BackdropPanelWidth), 128 },
        { nameof(VsExeConstants.BackdropPanelCount), 8 },
        { nameof(VsExeConstants.BackdropTop), -124 },
        { nameof(VsExeConstants.BackdropBottom), 4 },
        { nameof(VsExeConstants.BackdropDistance), 2520 },
        { nameof(VsExeConstants.BackdropScale), 0x7000 },
        { nameof(VsExeConstants.BackdropLastTexel), 127 },
        { nameof(VsExeConstants.BackdropScrollMask), 1023 },
        { nameof(VsExeConstants.FrameVSyncInterval), 3 },
    };

    [Theory]
    [MemberData(nameof(DesignValues))]
    public void Each_constant_read_from_VS_EXE_matches_the_design(string name, int expected)
    {
        Assert.Equal(expected, VsExeConstants.Read(GameData.File(VsExe)).Get(name));
    }

    [Fact]
    public void The_table_and_the_design_values_cover_the_same_constants_and_properties()
    {
        VsExeConstants constants = VsExeConstants.Read(GameData.File(VsExe));
        var names = DesignValues.Select(row => (string)row[0]).ToHashSet();

        Assert.Equal(names, VsExeConstants.Table.Select(c => c.Name).ToHashSet());
        Assert.Equal(VsExeConstants.Table.Count, VsExeConstants.Table.Select(c => c.Address).Distinct().Count());
        foreach (string name in names)
            Assert.Equal(constants.Get(name), typeof(VsExeConstants).GetProperty(name)!.GetValue(constants));
    }

    [Fact]
    public void Each_disassembly_immediate_matches_the_value_read()
    {
        VsExeConstants constants = VsExeConstants.Read(GameData.File(VsExe));

        foreach (ExeConstant constant in VsExeConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            bool negative = immediate.StartsWith('-');
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(negative ? -value : value, constants.Get(constant.Name));
        }
    }

    [Fact]
    public void The_eight_background_colours_are_those_of_the_design()
    {
        Assert.Equal(
            new ArenaColor[]
            {
                new(160, 208, 248), new(112, 200, 128), new(32, 40, 24), new(192, 192, 248),
                new(168, 208, 248), new(152, 224, 240), new(176, 184, 248), new(192, 160, 240),
            },
            VsExeConstants.Read(GameData.File(VsExe)).BackgroundColors);
    }

    // File offsets: 0x800 + address - 0x80020000.
    [Theory]
    // CameraPitch @ 0x8002790C: ori (0x34) becomes addiu (0x24), same immediate.
    [InlineData(0x810F, 0x34, 0x24, "'CameraPitch' at 0x8002790C")]
    // GroundCellLastTexel @ 0x8004165C and GroundCellSize @ 0x8004160C (high byte): same instructions, impossible values.
    [InlineData(0x21E5C, 0x1F, 0x00, "'GroundCellLastTexel' is 0")]
    [InlineData(0x21E0D, 0x01, 0x00, "'GroundCellSize' is 0")]
    // The green component of arena 1 @ 0x80082C34 becomes 0x1D0.
    [InlineData(0x63435, 0x00, 0x01, "'BackgroundColors' at 0x80082C34 holds 464")]
    public void A_different_executable_is_refused(int offset, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(VsExe));
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-modified-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => VsExeConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
