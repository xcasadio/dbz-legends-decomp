using DbzLegendsGame.Battle;

namespace DbzLegendsGame.Tests;

/// <summary>
/// The strongest variant of each habit, the alert habits and the common values, as the converter writes them. The converter
/// tests check every variant against VS.EXE.
/// </summary>
internal static class FighterAiValues
{
    public const int Seed = 20261223;

    public static readonly FighterAiSettings Settings = new()
    {
        NearDistance = 48,
        MediumDistance = 96,
        FarDistance = 512,
        HeightGap = 25,
        DecisionSeconds = 0.05f,
        HesitationSeconds = Steps(40),
        GuardSeconds = Steps(10),
        RetreatSeconds = Steps(20),
        FullKi = 16000,
        EvadeKi = 2000,
        CounterAttackerKi = 16,
        ActiveFighterCounters = true,
        FollowUpSpreadSeconds = 0.45f,
        AlertLaunchSeconds = Steps(4),
        AlertRushSeconds = Steps(16),
        MemoryLength = 8,
        ShotRepeats = 6,
        StrikeRepeats = 5,
        LaunchRepeats = 5,
        ShotAlertSeconds = Steps(160),
        StrikeAlertSeconds = Steps(100),
        LaunchAlertSeconds = Steps(120),
        RetaliationSeconds = Steps(60),
        Difficulties =
        [
            new() { AlertPercent = 30, EvadeBonus = 10, CounterBonus = 25, SparesTiredAttacker = false },
            new() { AlertPercent = 40, EvadeBonus = 15, CounterBonus = 35, SparesTiredAttacker = true },
            new() { AlertPercent = 50, EvadeBonus = 20, CounterBonus = 45, SparesTiredAttacker = true },
        ],
    };

    public static readonly FighterAiHabits Strong = new()
    {
        Defense = new() { EvadeDelaySeconds = Steps(3), EvadePercent = 40, CounterPercent = 40 },
        ReactionSeconds = Steps(2),
        Aura = new()
        {
            Hit = new() { Ki = 12800, Percent = 95 },
            Attacking = new() { Ki = 12800, Percent = 95 },
            Moving = new() { Ki = 4800, Percent = 95 },
            Idle = new() { Ki = 12800, Percent = 95 },
        },
        Near = new()
        {
            LowKi = 6400, RetreatPercent = 100, RetreatAuraPercent = 80, GuardPercent = 50,
            RushDelaySeconds = Steps(3), RushForwardPercent = 20, RushClockwisePercent = 25, RushCounterclockwisePercent = 25,
            LaunchForwardPercent = 7, LaunchUpPercent = 6, LaunchDownPercent = 7, StrikePercent = 73, ShotPercent = 7,
            ForwardPercent = 0, BackPercent = 0, ShotSeconds = Steps(2), MoveSeconds = Steps(1),
        },
        Medium = new()
        {
            LowKi = 6400, RetreatPercent = 100, RetreatAuraPercent = 80, GuardPercent = 50,
            LaunchForwardPercent = 10, LaunchUpPercent = 10, LaunchDownPercent = 10, ShotPercent = 20,
            ForwardPercent = 40, BackPercent = 0, ShotSeconds = Steps(6), MoveSeconds = Steps(3),
        },
        Far = new()
        {
            LowKi = 6400, ChargePercent = 100, ShotPercent = 20, ForwardPercent = 80, BackPercent = 0,
            ShotSeconds = Steps(8), MoveSeconds = Steps(4), AuraKi = 11200, AuraPercent = 70,
        },
        VeryFar = new()
        {
            LowKi = 8000, ChargePercent = 100, ShotPercent = 10, ForwardPercent = 90, BackPercent = 0,
            ShotSeconds = Steps(12), MoveSeconds = Steps(8), AuraKi = 12800, AuraPercent = 70,
        },
        ComboPercents = [90, 90, 85, 85, 80, 80, 70, 70, 50],
        FollowUps = new()
        {
            LaunchForward = Next(0, 20, 20, 20, 20),
            LaunchUp = Next(25, 0, 25, 25, 0),
            LaunchDown = Next(20, 40, 0, 20, 20),
            RushForward = Next(30, 35, 35, 0, 0),
            RushClockwise = Next(40, 30, 30, 0, 0),
            RushCounterclockwise = Next(40, 30, 30, 0, 0),
        },
    };

    public static readonly FighterAiHabits Alert = Strong with
    {
        Defense = new() { EvadeDelaySeconds = Steps(4), EvadePercent = 100, CounterPercent = 50 },
        ReactionSeconds = Steps(1),
        ComboPercents = [100],
    };

    /// <summary>Every character of a battle with the same habits, at every difficulty.</summary>
    public static readonly BattleAiData Everyone = new(Settings, Variants(Strong), new FighterAiProfileTable
    {
        Profiles = [.. from difficulty in Enumerable.Range(0, 3) from fighter in Enumerable.Range(1, 38) select Profile(difficulty, fighter)],
    });

    public static float Steps(int count) => (float)(count * FlightValues.Step);

    public static FighterAi Fighter(int difficulty = 0, FighterAiHabits? habits = null, FighterAiSettings? settings = null, int seed = Seed)
        => new(settings ?? Settings, Variants(habits ?? Strong), new FighterAiProfileTable { Profiles = [Profile(difficulty, 1)] },
            difficulty, 1, new Random(seed));

    private static FighterAiVariants Variants(FighterAiHabits habits) => new()
    {
        Defenses = [habits.Defense],
        ReactionSeconds = [habits.ReactionSeconds],
        Auras = [habits.Aura],
        Near = [habits.Near],
        Medium = [habits.Medium],
        Far = [habits.Far],
        VeryFar = [habits.VeryFar],
        ComboPercents = [habits.ComboPercents],
        FollowUps = [habits.FollowUps],
        Alert = Alert,
    };

    private static FighterAiProfile Profile(int difficulty, int fighter) => new()
    {
        Difficulty = difficulty, Fighter = fighter, Defense = 0, Reaction = 0, Aura = 0, Near = 0, Medium = 0, Far = 0, VeryFar = 0, Combo = 0, FollowUp = 0,
    };

    private static FighterAiFollowUp Next(int launchForward, int launchUp, int launchDown, int rushForward, int rushClockwise) => new()
    {
        LaunchForwardPercent = launchForward,
        LaunchUpPercent = launchUp,
        LaunchDownPercent = launchDown,
        RushForwardPercent = rushForward,
        RushClockwisePercent = rushClockwise,
    };
}
