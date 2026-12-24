using System.Globalization;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

public class BattleRulesConstantsTests
{
    private static readonly BattleRulesConstants Constants = BattleRulesConstants.Read(GameData.File(ConverterInputs.VsExe));
    private static readonly BattleFlightConstants Flight = BattleFlightConstants.Read(GameData.File(ConverterInputs.VsExe));

    // The rate of a battle: one step takes three pictures of the screen.
    private static readonly double StepsPerSecond = VsExeConstants.Read(GameData.File(ConverterInputs.VsExe)).FramesPerSecond;

    [Fact]
    public void The_start_places_are_those_of_the_design()
    {
        Assert.Equal([new GamePoint(160, 0, 0), new GamePoint(160, 0, -100), new GamePoint(160, 0, 100)], Constants.Team1Places);
        Assert.Equal([new GamePoint(-160, 0, 0), new GamePoint(-160, 0, 100), new GamePoint(-160, 0, -100)], Constants.Team2Places);
    }

    [Fact]
    public void The_rules_are_those_of_the_specs()
    {
        BattleRules rules = BattleRulesDataWriter.Rules(Constants, Flight, StepsPerSecond);

        Assert.Equal((1600f, 30000f), (rules.MaximumHealth, rules.BalanceLimit));
        Assert.Equal((1.25f, 2f, 1.5f), (rules.OneAgainstThreeFactor, rules.TwoAgainstThreeFactor, rules.OneAgainstTwoFactor));
        Assert.Equal(new BattlePlace(160, 0, 100), rules.Team1Places[1]);
        Assert.Equal(new BattlePlace(-160, 0, -100), rules.Team2Places[1]);
        Assert.Equal((4.01, 3.21, 0.05), (Round(rules.EnteringSeconds), Round(rules.KnockOutSeconds), Round(rules.SimultaneousKnockOutSeconds)));
        KnockOutEffect effect = rules.KnockOutEffect;
        Assert.Equal((2.06, 2.96, 2.41), (Round(effect.BlinkStart), Round(effect.BlinkEnd), Round(effect.BrightenStart)));
        Assert.Equal(0.05, Round(effect.BlinkSeconds));
        Assert.Equal((2.51, 3.01, 1.25, 0.13), (Round(effect.FlashStart), Round(effect.FlashPeak), Round(effect.FlashStrength), Round(effect.FlashFadeSeconds)));
        Assert.Equal((1.6, 1.6), (Round(rules.StartFadeSeconds), Round(rules.EndFadeSeconds)));
        BattleMusicSettings music = rules.Music;
        Assert.Equal((8, 8, 0.43, 0.8, 2.01), (music.FirstSequence, music.SequenceCount, Round(music.OpeningVolume), Round(music.RampSeconds), Round(music.SuperAttackFadeSeconds)));
    }

    [Fact]
    public void The_values_of_the_display_are_those_of_the_specs()
    {
        BattleHudSettings hud = BattleRulesDataWriter.HudSettings(Constants, StepsPerSecond);

        Assert.Equal((399.0, 20f, 20.0), (Math.Round(hud.HealthFastPerSecond), hud.HealthFastGap, Math.Round(hud.HealthSlowPerSecond)));
        Assert.Equal((0.4, 0.4, 3.21), (Round(hud.FaceSeconds), Round(hud.RecordMoveSeconds), Round(hud.RecordHoldSeconds)));
        Assert.Equal((2, 99), (hud.MinimumCombo, hud.MaximumCombo));
        Assert.Equal((20.0, 160.0, 398.0, 4686.0, 128f), (Math.Round(hud.GaugeScrollMinimum), Math.Round(hud.GaugeScrollMaximum),
            Math.Round(hud.GaugeScrollAcceleration), Math.Round(hud.GaugeFollowPerSecond), hud.GaugeScrollLength));
    }

    [Fact]
    public void The_default_battle_is_three_against_three_with_a_player()
    {
        BattleConfiguration battle = BattleRulesDataWriter.DefaultBattle;

        Assert.Equal((BattleController.Player1, BattleController.Ai, 4), (battle.Team1.Controller, battle.Team2.Controller, battle.Arena));
        Assert.Equal((3, 3), (battle.Team1.Fighters.Count, battle.Team2.Fighters.Count));
    }

    [Fact]
    public void Each_constant_is_a_property_and_its_disassembly_gives_its_value()
    {
        Assert.Equal(BattleRulesConstants.Table.Count, BattleRulesConstants.Table.Select(constant => constant.Address).Distinct().Count());
        foreach (ExeConstant constant in BattleRulesConstants.Table)
        {
            string immediate = constant.Disassembly[(constant.Disassembly.LastIndexOf(',') + 1)..];
            int value = int.Parse(immediate.TrimStart('-')[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            Assert.Equal(immediate.StartsWith('-') ? -value : value, Constants.Get(constant.Name));
            Assert.Equal(Constants.Get(constant.Name), typeof(BattleRulesConstants).GetProperty(constant.Name)!.GetValue(Constants));
        }
    }

    // File offsets: 0x800 + address - 0x80020000.
    [Theory]
    // KnockOutSteps @ 0x8005A7DC: ori (0x34) becomes addiu (0x24), same immediate.
    [InlineData(0x3AFDF, 0x34, 0x24, "'KnockOutSteps' at 0x8005A7DC")]
    // KnockOutSteps: same instruction, a K.-O. shorter than its blinking.
    [InlineData(0x3AFDC, 0x40, 0x10, "not in their order")]
    // The factor of team 2 @ 0x80056160 is not the one of team 1.
    [InlineData(0x36960, 0x05, 0x07, "'OneAgainstThree of team 2' at 0x80056160 is 7")]
    // FaceSteps @ 0x80056F7C: impossible value.
    [InlineData(0x3777C, 0x08, 0x00, "'FaceSteps' is 0")]
    // The division by 4 @ 0x80056128, sra 2, becomes sra 3.
    [InlineData(0x36928, 0x83, 0xC3, "'AdvantageDivisor' at 0x80056128")]
    public void A_different_executable_is_refused(int offset, byte before, byte after, string message)
    {
        byte[] file = File.ReadAllBytes(GameData.File(ConverterInputs.VsExe));
        Assert.Equal(before, file[offset]);
        file[offset] = after;
        string modified = Path.Combine(Path.GetTempPath(), $"VS-rules-{Guid.NewGuid():N}.EXE");
        File.WriteAllBytes(modified, file);
        try
        {
            var exception = Assert.Throws<InvalidDataException>(() => BattleRulesConstants.Read(modified));
            Assert.Contains(message, exception.Message);
        }
        finally
        {
            File.Delete(modified);
        }
    }

    private static double Round(float value) => Math.Round(value, 2);
}
