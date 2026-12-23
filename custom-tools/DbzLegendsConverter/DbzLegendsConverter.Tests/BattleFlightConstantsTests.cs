using System.Globalization;
using DbzLegendsConverter;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class BattleFlightConstantsTests
{
    private static readonly BattleFlightConstants Constants = BattleFlightConstants.Read(GameData.File(ConverterInputs.VsExe));

    // The values of design.md (add-battle-flight), for one step. Those of 1 were also measured in the emulator.
    [Theory]
    [InlineData(1, 37, 35, 42)]
    [InlineData(25, 31, 30, 64)]
    [InlineData(4, 35, 33, 57)]
    [InlineData(38, 38, 35, 35)]
    public void The_speeds_and_the_aura_cost_of_a_fighter_are_those_of_the_design(int number, int forward, int back, int cost)
    {
        FighterFlight fighter = Constants.Fighters[number - 1];

        Assert.Equal(new FighterFlight(number, forward, back, cost), fighter);
    }

    [Fact]
    public void The_38_fighters_have_the_ranges_of_the_study()
    {
        Assert.Equal(Enumerable.Range(1, 38), Constants.Fighters.Select(fighter => fighter.Number));
        Assert.Equal((31, 40), (Constants.Fighters.Min(fighter => fighter.ForwardSpeed), Constants.Fighters.Max(fighter => fighter.ForwardSpeed)));
        Assert.Equal((30, 37), (Constants.Fighters.Min(fighter => fighter.BackSpeed), Constants.Fighters.Max(fighter => fighter.BackSpeed)));
        Assert.Equal(31, Constants.Fighters[24].ForwardSpeed);
    }

    [Fact]
    public void The_ki_and_the_dash_are_those_of_the_design()
    {
        Assert.Equal((300, 16000), (Constants.KiChargeStep, Constants.KiMaximum));
        Assert.Equal((400, 60, 400), (Constants.ExhaustionThreshold, Constants.ExhaustionSteps, Constants.ExhaustionEndKi));
        Assert.Equal((50, 15), (Constants.DashSpeed, Constants.DashSteps));
        Assert.Equal((-1024, -1536, -1024), (Constants.DashUpAngle, Constants.DashDownAngle, Constants.DashLeftAngle));
        Assert.Equal((4, 5), (Constants.DoubleTapSteps, Constants.DoubleTapBufferSteps));
        Assert.Equal((1600, 16000), (Constants.StartHealth, Constants.StartKi));
        Assert.Equal(25, Constants.ApproachDistance);
        Assert.Equal((255, 128), (Constants.AuraTint, Constants.PlainTint));
    }

    [Fact]
    public void The_limits_and_the_start_places_are_those_of_the_design()
    {
        Assert.Equal((-480, 480, -480, 480, -768), (Constants.ArenaMinX, Constants.ArenaMaxX, Constants.ArenaMinZ, Constants.ArenaMaxZ, Constants.ArenaTop));
        Assert.Equal(new GamePoint(160, 0, 0), Constants.PlayerStart);
        Assert.Equal(new GamePoint(-160, 0, 0), Constants.OpponentStart);
    }

    // The five framings measured in the emulator: H, V, distance.
    [Theory]
    [InlineData(100, 0, 692)]
    [InlineData(400, 0, 1142)]
    [InlineData(800, 0, 1742)]
    [InlineData(100, 300, 1901)]
    [InlineData(400, 768, 3840)]
    public void The_camera_formula_gives_the_measured_distances(int width, int height, int measured)
    {
        double distance = Math.Min(
            BattleFlightConstants.CombatDistancePerWidth * width + BattleFlightConstants.CombatDistancePerHeight * height
                + (Constants.CombatDistanceBase + Constants.CombatDistanceBias) / 2.0,
            (Constants.CombatDistanceLimit + Constants.CombatDistanceBias) / 2.0);

        Assert.InRange(distance, measured * 0.99, measured * 1.01);
    }

    [Fact]
    public void The_camera_values_are_those_of_the_design()
    {
        Assert.Equal((192, 2048, 256), (Constants.CombatPitch, Constants.CombatYaw, Constants.CombatNearGap));
        Assert.Equal((0.375, 0.859375), (BattleFlightConstants.CombatDropPerWidth, BattleFlightConstants.CombatDropPerHeight));
        Assert.Equal((-9, -192), (Constants.IntroHeightStep, Constants.IntroHeightEnd));
        Assert.Equal((-1, 208), (Constants.IntroPitchStep, Constants.IntroPitchEnd));
        Assert.Equal((-4, 32, 80), (Constants.IntroDistanceStep, Constants.IntroYawStep, Constants.IntroSteps));
    }

    [Fact]
    public void The_clouds_are_those_of_the_design()
    {
        Assert.Equal(80, Constants.Clouds.Count);
        Assert.Equal(new GamePoint(-600, -600, -600), Constants.Clouds[0]);
        Assert.Equal((600, 1400), (-Constants.Clouds.Max(cloud => cloud.Y), -Constants.Clouds.Min(cloud => cloud.Y)));
        Assert.All(Constants.Clouds, cloud => Assert.True(Math.Abs(cloud.X) <= 3800 && Math.Abs(cloud.Z) <= 3600));
        Assert.Equal(5, Constants.CloudUnitsPerPixel);
        Assert.Equal(1000, Constants.CloudHiddenRange);
        for (int arena = 1; arena <= VsExeConstants.ArenaCount; arena++)
        {
            (int, int, int, int) expected = arena is 3 or 7 ? (0, 0, 88, 40) : (8, 0, 96, 32);
            Assert.Equal(expected, (Constants.CloudGroupOf(arena).U, Constants.CloudGroupOf(arena).V, Constants.CloudGroupOf(arena).Width, Constants.CloudGroupOf(arena).Height));
        }
    }

    [Fact]
    public void Each_constant_is_a_property_and_its_disassembly_gives_its_value()
    {
        Assert.Equal(BattleFlightConstants.Table.Count, BattleFlightConstants.Table.Select(constant => constant.Address).Distinct().Count());
        foreach (ExeConstant constant in BattleFlightConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            Assert.Equal(immediate.StartsWith('-') ? -value : value, Constants.Get(constant.Name));
            Assert.Equal(Constants.Get(constant.Name), typeof(BattleFlightConstants).GetProperty(constant.Name)!.GetValue(Constants));
        }
    }

    // File offsets: 0x800 + address - 0x80020000.
    [Theory]
    // DashSpeed @ 0x8004ACEC: ori (0x34) becomes addiu (0x24), same immediate.
    [InlineData(0x2B4EF, 0x34, 0x24, "'DashSpeed' at 0x8004ACEC")]
    // DashSteps @ 0x8004ACE0: same instruction, impossible value.
    [InlineData(0x2B4E0, 0x0F, 0x00, "'DashSteps' is 0")]
    // The last shift of the aura speed @ 0x8004A7CC, sra 2, becomes sra 3.
    [InlineData(0x2AFCC, 0x83, 0xC3, "'AuraSpeedFactor' at 0x8004A7CC")]
    // The forward speed of fighter 1 @ 0x8008302E.
    [InlineData(0x6382E, 0x25, 0x00, "fighter 1 has the speeds 0 (0x8008302E)")]
    // The approach operation @ 0x8010213C.
    [InlineData(0xE293C, 0x0A, 0x0B, "'ApproachDistance' at 0x8010213C holds 0x0B, expected 0x0A")]
    // The cloud group @ 0x80082720 gets two parts.
    [InlineData(0x62F20, 0x01, 0x02, "'CloudGroup' at 0x80082720")]
    public void A_different_executable_is_refused(int offset, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-flight-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => BattleFlightConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }
}
