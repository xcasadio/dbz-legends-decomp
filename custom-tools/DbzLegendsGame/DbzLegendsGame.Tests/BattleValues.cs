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
            BlinkStart = 2.06f, BlinkEnd = 2.96f, BlinkSeconds = 0.05f, BrightenStart = 2.41f, BrightenPerSecond = 5,
            FlashStart = 2.51f, FlashPeak = 3.01f, FlashStrength = 1.25f, FlashFadeSeconds = 0.125f,
        },
        StartFadeSeconds = 1.6f, EndFadeSeconds = 1.6f,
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

    /// <summary>One scene that takes 500 health, for every fighter.</summary>
    public static SuperSceneTable SuperScenes { get; } = new()
    {
        Scenes = [new(1, "CH_01", 500, "sequence-00")],
        Characters = [.. Enumerable.Range(1, 38).Select(number => new SuperSceneCharacter(number, [1]))],
        Groups = [], Bonuses = [],
        AttackerPlaces = [new(400, 0, 0), new(500, 0, 400), new(400, 0, -400)],
        TargetPlaces = [new(-400, 0, 0), new(-500, 0, -400), new(-400, 0, 400)],
    };

    public static BattleConfiguration Battle(
        int team1 = 3, int team2 = 3, BattleController first = BattleController.Player1, BattleController second = BattleController.Player2)
        => BattleConfiguration.Create(
            new BattleTeam(first, Enumerable.Range(1, team1).ToArray()), new BattleTeam(second, Enumerable.Range(11, team2).ToArray()), 4, BattleDifficulty.Normal);
}
