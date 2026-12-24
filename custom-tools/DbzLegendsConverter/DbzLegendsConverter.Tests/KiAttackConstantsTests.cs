using System.Globalization;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class KiAttackConstantsTests
{
    private static readonly KiAttackConstants Constants = KiAttackConstants.Read(GameData.File(ConverterInputs.VsExe));

    // The values of design.md (add-fighter-ki-attacks). Those of 1 were also measured in the emulator.
    [Theory]
    [InlineData(1, 20, 200, 1)]
    [InlineData(3, 30, 150, 1)]
    [InlineData(21, 10, 175, 1)]
    [InlineData(34, 25, 150, 3)]
    public void The_shots_of_a_fighter_are_those_of_the_design(int number, int shots, int kiPerShot, int power)
    {
        FighterKiAttack fighter = Constants.Fighters[number - 1];

        Assert.Equal((number, shots, kiPerShot, power), (fighter.Number, fighter.Shots, fighter.KiPerShot, fighter.Power));
    }

    [Fact]
    public void The_flight_of_a_blast_is_that_of_the_design()
    {
        Assert.Equal((40, 1), (Constants.ChargeSteps, Constants.MinimumShots));
        Assert.Equal((32, 40), (Constants.BlastSpeed, Constants.BlastLifeSteps));
        Assert.Equal(1.125f, Constants.EffectUnitsPerPixel);
        // -135 to +135 degrees.
        Assert.Equal((-0x600, 0xC00), (Constants.DeflectionStart, KiAttackConstants.DeflectionRange));
        // 22.5 degrees down, 45 degrees up.
        Assert.Equal((0x100, 0x200), (Constants.AimDownSlope, Constants.AimUpSlope));
    }

    [Fact]
    public void The_auras_are_those_of_the_study()
    {
        FighterKiAttack first = Constants.Fighters[0];

        Assert.Equal(new FighterAuraForm(30, new GamePoint(2300, 2300, 3000)), first.MotionAura);
        Assert.Equal(new FighterAuraForm(20, new GamePoint(1800, 1800, 2200)), first.UprightAura);
        Assert.Equal((0x1200, 0x1200), first.FlameScale);
        Assert.Equal((0, 1, 9), (first.AuraColor, Constants.Fighters[2].AuraColor, Constants.Fighters[3].AuraColor));
        Assert.Equal(Enumerable.Range(1, 38), Constants.Fighters.Select(fighter => fighter.Number));
        Assert.All(Constants.Fighters, fighter => Assert.True(fighter.FlameScale.X > 0 && fighter.FlameScale.Y > 0));
        Assert.All(Constants.Fighters, fighter => Assert.True(fighter.MotionAura.Scale.Z > 0 && fighter.UprightAura.Scale.Z > 0));
    }

    [Fact]
    public void Each_constant_is_a_property_and_its_disassembly_gives_its_value()
    {
        Assert.Equal(KiAttackConstants.Table.Count, KiAttackConstants.Table.Select(constant => constant.Address).Distinct().Count());
        foreach (ExeConstant constant in KiAttackConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            Assert.Equal(immediate.StartsWith('-') ? -value : value, Constants.Get(constant.Name));
            Assert.Equal(Constants.Get(constant.Name), typeof(KiAttackConstants).GetProperty(constant.Name)!.GetValue(Constants));
        }
    }

    [Theory]
    // ori becomes addiu, same immediate.
    [InlineData(0x8004BFBF, 0x34, 0x24, "'ChargeSteps' at 0x8004BFBC")]
    // Same instruction, another value.
    [InlineData(0x8004BFBC, 0x28, 0x20, "'ChargeLimit' is 41, but 'ChargeSteps' is 32")]
    // The last shift of the ki per shot, sra 3, becomes sra 2.
    [InlineData(0x8004A3C4, 0xC3, 0x83, "'KiCostDivisor' at 0x8004A3C4")]
    // The shots of fighter 1.
    [InlineData(0x800835CC, 0x14, 0x00, "fighter 1 has 0 shots (0x800835CC)")]
    // The first threshold of the spread.
    [InlineData(0x80104D72, 0x0A, 0x0B, "'Spread' at 0x80104D72 holds 0x0B, expected 0x0A")]
    [InlineData(0x80021AC6, 0x28, 0x00, "'BlastLifeSteps' at 0x80021AC6 is 0")]
    public void A_different_executable_is_refused(uint address, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        int offset = (int)(address - 0x80020000 + 0x800);
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-ki-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => KiAttackConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
