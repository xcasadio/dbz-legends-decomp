using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class FighterAiConstantsTests
{
    private const int Defense = 0, Reaction = 1, Aura = 2, Near = 3, Medium = 4, Far = 5, VeryFar = 6, Combo = 7, FollowUp = 8;

    private static readonly FighterAiConstants Constants = FighterAiConstants.Read(GameData.File(ConverterInputs.VsExe));

    [Theory]
    [InlineData(Defense, new byte[] { 3, 40, 40 }, new byte[] { 8, 5, 10 })]
    [InlineData(Reaction, new byte[] { 2 }, new byte[] { 8 })]
    [InlineData(Aura, new byte[] { 128, 95, 128, 95, 48, 95, 128, 95 }, new byte[] { 64, 80, 64, 80, 48, 80, 64, 80 })]
    [InlineData(Near, new byte[] { 64, 100, 80, 50, 3, 20, 25, 25, 7, 6, 7, 73, 7, 0, 0, 2, 1 }, new byte[] { 32, 80, 30, 15, 10, 10, 5, 5, 7, 6, 7, 33, 7, 10, 10, 4, 6 })]
    [InlineData(Medium, new byte[] { 64, 100, 80, 50, 10, 10, 10, 20, 40, 0, 6, 3 }, new byte[] { 32, 90, 40, 15, 10, 10, 10, 5, 20, 0, 11, 8 })]
    [InlineData(Far, new byte[] { 64, 100, 20, 80, 0, 8, 4, 112, 70 }, new byte[] { 64, 80, 10, 50, 0, 10, 7, 112, 30 })]
    [InlineData(VeryFar, new byte[] { 80, 100, 10, 90, 0, 12, 8, 128, 70 }, new byte[] { 80, 80, 10, 50, 0, 16, 18, 128, 30 })]
    [InlineData(Combo, new byte[] { 90, 90, 85, 85, 80, 80, 70, 70, 50 }, new byte[] { 40, 35, 50, 60, 70, 80, 90, 30, 10 })]
    public void The_strongest_and_the_weakest_variants_are_those_of_the_design(int table, byte[] strongest, byte[] weakest)
    {
        Assert.Equal(FighterAiConstants.VariantCount, Constants.Variants[table].Count);
        Assert.Equal(strongest, Constants.Variants[table][0]);
        Assert.Equal(weakest, Constants.Variants[table][5]);
    }

    [Fact]
    public void The_follow_ups_have_a_row_for_each_attack_before()
    {
        Assert.Equal(new byte[] { 0, 20, 20, 20, 20, 20 }, Constants.Variants[FollowUp][0][..6]);
        Assert.Equal(new byte[] { 40, 30, 30, 0, 0, 0 }, Constants.Variants[FollowUp][5][^6..]);
    }

    [Fact]
    public void The_alert_habits_are_those_of_the_design()
    {
        Assert.Equal(new byte[] { 4, 100, 50 }, Constants.Alert[Defense]);
        Assert.Equal(new byte[] { 1 }, Constants.Alert[Reaction]);
        Assert.All(Constants.Alert[Combo], percent => Assert.Equal(100, percent));
    }

    // The entries 0, 38 and 76, not the entries 37 and 74 that the game reads.
    [Theory]
    [InlineData(0, 1, 0)]
    [InlineData(0, 38, 37)]
    [InlineData(1, 1, 38)]
    [InlineData(2, 1, 76)]
    [InlineData(2, 38, 113)]
    public void The_profiles_of_a_difficulty_start_38_entries_after_the_one_before(int difficulty, int fighter, int entry)
    {
        Assert.Equal(114, Constants.Profiles.Count);
        Assert.Same(Constants.Profiles[entry], Constants.Profile(difficulty, fighter));
    }

    [Fact]
    public void The_profile_of_the_first_fighter_is_that_of_the_design()
        => Assert.Equal(new byte[] { 4, 4, 4, 3, 3, 5, 5, 1, 2 }, Constants.Profile(0, 1));

    // Why 38: designers who changed the difficulty left some fighters as they were.
    [Fact]
    public void Eight_fighters_keep_their_profile_from_a_difficulty_to_another()
    {
        for (int difficulty = 1; difficulty < 3; difficulty++)
            Assert.Equal(8, Enumerable.Range(1, 37).Count(fighter => Constants.Profile(0, fighter).SequenceEqual(Constants.Profile(difficulty, fighter))));
        Assert.Equal(0, Enumerable.Range(0, 37).Count(entry => Constants.Profiles[entry].SequenceEqual(Constants.Profiles[entry + 37])));
    }

    [Fact]
    public void Each_constant_is_a_property_and_its_disassembly_gives_its_value()
    {
        Assert.Equal(FighterAiConstants.Table.Count, FighterAiConstants.Table.Select(constant => constant.Address).Distinct().Count());
        foreach (ExeConstant constant in FighterAiConstants.Table)
        {
            int value = int.Parse(constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 3)..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            Assert.Equal(value, Constants.Get(constant.Name));
            Assert.Equal(value, typeof(FighterAiConstants).GetProperty(constant.Name)!.GetValue(Constants));
        }
    }

    // File offsets: 0x800 + address - 0x80020000.
    [Theory]
    // NearDistance @ 0x80024CE8: slti (0x28) becomes sltiu (0x2C).
    [InlineData(0x54EB, 0x28, 0x2C, "'NearDistance' at 0x80024CE8")]
    // The multiplication by 37 @ 0x80059504.
    [InlineData(0x39D04, 0xC0, 0x80, "'ProfileIndex' at 0x80059504")]
    // The chance to evade of the first variant @ 0x8007FF35.
    [InlineData(0x60735, 0x28, 0x65, "'Defense 0' at 0x8007FF35 is 101")]
    // The first profile @ 0x800802DC.
    [InlineData(0x60ADC, 0x04, 0x06, "'Profile 0' at 0x800802DC asks for the variant 6 of 'Defense'")]
    public void A_different_executable_is_refused(int offset, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-ai-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => FighterAiConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
