using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Tests;

/// <summary>The values the converter writes, rounded (openspec/changes/add-battle-teams-and-hud, design).</summary>
internal static class BattleValues
{
    public static BattleRules Rules { get; } = new()
    {
        MaximumHealth = 1600,
        Team1Places = [new(160, 0, 0), new(160, 0, 100), new(160, 0, -100)],
        Team2Places = [new(-160, 0, 0), new(-160, 0, -100), new(-160, 0, 100)],
        EnteringSeconds = 4,
        BalanceLimit = 30000,
        OneAgainstThreeFactor = 1.25f,
        TwoAgainstThreeFactor = 2,
        OneAgainstTwoFactor = 1.5f,
        KnockOutSeconds = 3.21f,
        SimultaneousKnockOutSeconds = 0.05f,
        KnockOutEffect = new KnockOutEffect
        {
            BlinkStart = 2.06f, BlinkEnd = 2.96f, BrightenStart = 2.41f, BrightenPerSecond = 5,
            FlashStart = 2.51f, FlashPeak = 3.01f, FlashStrength = 0.63f, FlashFadeSeconds = 0.125f,
        },
        Music = new BattleMusicSettings { FirstSequence = 8, SequenceCount = 8, OpeningVolume = 0.43f, RampSeconds = 0.8f, SuperAttackFadeSeconds = 2 },
    };

    public static BattleHudSettings Hud { get; } = new()
    {
        HealthFastPerSecond = 399,
        HealthFastGap = 20,
        HealthSlowPerSecond = 20,
        FaceSeconds = 0.4f,
        MinimumCombo = 2,
        MaximumCombo = 99,
        RecordMoveSeconds = 0.4f,
        RecordHoldSeconds = 3.21f,
        GaugeScrollMinimum = 20,
        GaugeScrollMaximum = 160,
        GaugeScrollAcceleration = 398,
        GaugeFollowPerSecond = 4686,
        GaugeScrollLength = 128,
    };

    public static BattleConfiguration Battle(
        int team1 = 3, int team2 = 3, BattleController first = BattleController.Player1, BattleController second = BattleController.Player2)
        => BattleConfiguration.Create(
            new BattleTeam(first, Enumerable.Range(1, team1).ToArray()), new BattleTeam(second, Enumerable.Range(11, team2).ToArray()), 4, BattleDifficulty.Normal);
}
