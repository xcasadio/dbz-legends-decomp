using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class VsExeConstantsTests
{
    private const string VsExe = "VS.EXE";

    // The values of design.md (add-battle-arena-conversion, then add-fighter-sprite-conversion).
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
        { nameof(VsExeConstants.FighterScaleXBias), 0x249 },
        { nameof(VsExeConstants.FighterScaleYBias), 0x249 },
        { nameof(VsExeConstants.ShadowScaleXBias), 0x800 },
        { nameof(VsExeConstants.ShadowScaleYBias), 0x800 },
        { nameof(VsExeConstants.ShadowClut), 32000 },
        { nameof(VsExeConstants.ShadowColor), 0x8000 },
        { nameof(VsExeConstants.ShadowClutRow), 500 },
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

    [Fact]
    public void The_fighter_values_are_those_of_the_design()
    {
        VsExeConstants constants = VsExeConstants.Read(GameData.File(VsExe));

        Assert.Equal(1.1428, constants.FighterUnitsPerPixel, 4);
        Assert.Equal(48, constants.ShadowGroup.Width * constants.ShadowUnitsPerPixel);
        Assert.Equal((8, 168, 32, 32), (constants.ShadowGroup.U, constants.ShadowGroup.V, constants.ShadowGroup.Width, constants.ShadowGroup.Height));
        Assert.Equal(new FighterIdle(Sequence: 0, DelayRow: 3, Steps: 8), constants.IdleOnGround);
        Assert.Equal(new FighterIdle(Sequence: 1, DelayRow: 1, Steps: 8), constants.IdleInAir);
        Assert.Equal(new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 3, 3, 2, 2, 1, 1, 0 }, constants.FighterViews.Select(view => view.View));
        Assert.Equal(Enumerable.Range(0, 16).Select(i => i is >= 9 and <= 14), constants.FighterViews.Select(view => view.Mirrored));
    }

    [Fact]
    public void The_38_fighters_use_the_36_archives_of_the_disc()
    {
        IReadOnlyList<string> files = VsExeConstants.Read(GameData.File(VsExe)).FighterFiles;
        string disc = Path.GetDirectoryName(GameData.File(VsExe))!;
        IEnumerable<string> archives = new[] { "AT1", "AT2" }
            .SelectMany(folder => Directory.GetFiles(Path.Combine(disc, folder), "*.B").Select(file => Path.Combine(folder, Path.GetFileName(file))));

        Assert.Equal(38, files.Count);
        Assert.Equal(Path.Combine("AT1", "GKN.B"), files[0]);
        Assert.Equal(archives.Order(), files.Distinct().Order());
        Assert.Equal(
            new[] { Path.Combine("AT2", "VG.B"), Path.Combine("AT2", "VGI.B") },
            files.GroupBy(file => file).Where(group => group.Count() > 1).Select(group => group.Key).Order());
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
    // FighterScaleXBias @ 0x800478C4: ori becomes addiu; then another value than the y scale.
    [InlineData(0x280C7, 0x34, 0x24, "'FighterScaleXBias' at 0x800478C4")]
    [InlineData(0x280C4, 0x49, 0x48, "'FighterScaleYBias' is 585, expected 584")]
    // The view of the third sector @ 0x80082E28 becomes 5.
    [InlineData(0x63628, 0x01, 0x05, "'FighterViews' at 0x80082E28 holds 0x5")]
    // The folder of the first archive @ 0x80083320 becomes BT1.
    [InlineData(0x63B21, 0x41, 0x42, "'FighterFiles' at 0x80083320")]
    // The idle stream: the sequence on the ground @ 0x8010208C, the delay row in the air @ 0x801020CD.
    [InlineData(0xE288C, 0x00, 0x02, "'IdleStream' at 0x8010208C holds 0x02, expected 0x00")]
    [InlineData(0xE28CD, 0x01, 0x03, "'IdleStream' at 0x801020CD holds 0x03, expected 0x01")]
    // The shadow group @ 0x8007F7B8 gets two parts.
    [InlineData(0x5FFB8, 0x01, 0x02, "'ShadowGroup' at 0x8007F7B8")]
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
