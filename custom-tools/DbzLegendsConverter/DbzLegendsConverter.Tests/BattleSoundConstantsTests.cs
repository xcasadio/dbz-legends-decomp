using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class BattleSoundConstantsTests
{
    private static BattleSoundConstants Read() => BattleSoundConstants.Read(GameData.File(ConverterInputs.VsExe));

    // The values of design.md (add-battle-sound-conversion).
    public static TheoryData<string, int> DesignValues => new()
    {
        { nameof(BattleSoundConstants.FighterVoiceFirstNote), 36 },
        { nameof(BattleSoundConstants.SuperAttackFirstNote), 36 },
        { nameof(BattleSoundConstants.FighterVoiceVolume), 0x38 },
        { nameof(BattleSoundConstants.CueVolume), 0x40 },
        { nameof(BattleSoundConstants.VoiceClipVolume), 0x3FFF },
        { nameof(BattleSoundConstants.VoiceClipPitch), 0x400 },
        { nameof(BattleSoundConstants.MusicBankHeaderSector), 0xA0 },
        { nameof(BattleSoundConstants.MusicVolume), 82 },
        { nameof(BattleSoundConstants.MusicVoiceCount), 17 },
        { nameof(BattleSoundConstants.ReverbType), 2 },
        { nameof(BattleSoundConstants.ReverbDepth), 5 },
    };

    [Theory]
    [MemberData(nameof(DesignValues))]
    public void Each_constant_read_from_VS_EXE_matches_the_design(string name, int expected)
    {
        BattleSoundConstants constants = Read();

        Assert.Equal(expected, constants.Get(name));
        Assert.Equal(expected, typeof(BattleSoundConstants).GetProperty(name)!.GetValue(constants));
    }

    [Fact]
    public void The_table_and_the_design_values_cover_the_same_constants()
    {
        BattleSoundConstants constants = Read();

        Assert.Equal(DesignValues.Select(row => (string)row[0]).ToHashSet(), BattleSoundConstants.Table.Select(c => c.Name).ToHashSet());
        Assert.Equal(BattleSoundConstants.Table.Count, BattleSoundConstants.Table.Select(c => c.Address).Distinct().Count());
        foreach (ExeConstant constant in BattleSoundConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 3)..];
            Assert.Equal(int.Parse(immediate, NumberStyles.HexNumber, CultureInfo.InvariantCulture), constants.Get(constant.Name));
        }
    }

    [Fact]
    public void The_tables_are_those_of_the_study()
    {
        BattleSoundConstants constants = Read();

        Assert.Equal(22, constants.Cues.Count);
        Assert.Equal(new BattleCue(0, 0, 24), constants.Cues[0]);
        Assert.Equal(new BattleCue(1, 0, 41), constants.Cues[10]);
        Assert.Equal(new BattleCue(2, 5, 60), constants.Cues[21]);
        Assert.Equal(192, constants.PitchTable.Count);
        Assert.Equal((0x100E, 0x2000 - 0x1E), (constants.PitchTable[1], constants.PitchTable[191]));
        Assert.Equal(19, constants.Sequences.Count);
        Assert.Equal(new SequencePosition(0x974, true), constants.Sequences[1]);
        Assert.Equal(new SequencePosition(0xB0 * 2048, false), constants.Sequences[8]);
        Assert.Equal(new SequencePosition(0xDB * 2048, false), constants.Sequences[18]);
        // The same values as the sound registers of the emulator's saved states.
        Assert.Equal(0xFC18, constants.ReverbWorkAreaStart);
        Assert.Equal(new ushort[] { 0x33, 0x25, 0x70F0, 0x4FA8 }, constants.ReverbRegisters.Take(4));
        Assert.Equal(new ushort[] { 0x8000, 0x8000 }, constants.ReverbRegisters.TakeLast(2));
    }

    // File offsets: 0x800 + address - 0x80020000.
    [Theory]
    // CueVolume @ 0x8005EDA0: ori (0x34) becomes addiu (0x24), same immediate.
    [InlineData(0x3F5A3, 0x34, 0x24, "'CueVolume' at 0x8005EDA0")]
    // MusicVoiceCount @ 0x8005D2B8: the same instruction with an impossible value.
    [InlineData(0x3DAB8, 0x11, 0x20, "'MusicVoiceCount' is 32")]
    // The padding byte of the second cue @ 0x80084C14.
    [InlineData(0x65417, 0x00, 0x01, "'Cues' at 0x80084C14")]
    // The second entry of the pitch table @ 0x80085702 no longer rises.
    [InlineData(0x65F03, 0x10, 0x00, "'PitchTable' at 0x80085700")]
    // The address of the second sequence @ 0x80084820 goes before the first one.
    [InlineData(0x65022, 0x1B, 0x1A, "'Sequences' at 0x80084820")]
    public void A_different_executable_is_refused(int offset, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-modified-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => BattleSoundConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
