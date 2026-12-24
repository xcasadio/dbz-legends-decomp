using System.Globalization;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Which of the common sounds of a battle goes with what happens in it (docs/FIGHTER_MELEE_COMBAT.md).</summary>
public static class BattleCues
{
    public const int Strike = 1;
    public const int LaunchUp = 5;
    public const int LaunchDown = 6;
    public const int LaunchForward = 7;
    public const int KiBlast = 9;
    public const int Bounce = 13;
    public const int LaunchedVertically = 15;
    public const int LaunchedAway = 16;
    public const int Counter = 22;

    // A blow of a rush has one of the first sounds, at random.
    private const int RushCues = 4;
    private const string EventPrefix = "Cue";

    /// <summary>Every sound this class can choose.</summary>
    public static readonly IReadOnlyList<int> All =
        [.. Enumerable.Range(1, RushCues), LaunchUp, LaunchDown, LaunchForward, KiBlast, Bounce, LaunchedVertically, LaunchedAway, Counter];

    /// <summary>The name of the sound in the catalog.</summary>
    public static string SoundName(int cue) => string.Create(CultureInfo.InvariantCulture, $"battle-cue-{cue:D2}");

    /// <summary>The event of an animation that plays a sound: "Cue13".</summary>
    public static string AnimationEvent(int cue) => EventPrefix + cue.ToString(CultureInfo.InvariantCulture);

    /// <summary>The sound an event of an animation asks for, or null when the event is another one.</summary>
    public static int? OfAnimationEvent(string eventName)
    {
        ArgumentNullException.ThrowIfNull(eventName);
        return eventName.StartsWith(EventPrefix, StringComparison.Ordinal)
               && int.TryParse(eventName.AsSpan(EventPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int cue)
            ? cue
            : null;
    }

    /// <summary>The sound of an event of the battle, or null. A guarded blow sounds like one that lands.</summary>
    public static int? Of(IBattleEvent battleEvent, Random random)
    {
        ArgumentNullException.ThrowIfNull(battleEvent);
        ArgumentNullException.ThrowIfNull(random);
        return battleEvent switch
        {
            HitLanded hit => OfBlow(hit.Attack, random),
            HitGuarded hit => OfBlow(hit.Attack, random),
            HitCountered => Counter,
            ReactionStarted { Reaction: FighterReaction.LaunchedUp or FighterReaction.LaunchedDown } => LaunchedVertically,
            ReactionStarted { Reaction: FighterReaction.LaunchedAway } => LaunchedAway,
            _ => null,
        };
    }

    private static int? OfBlow(FighterAction attack, Random random) => attack switch
    {
        FighterAction.Strike => Strike,
        FighterAction.LaunchUp => LaunchUp,
        FighterAction.LaunchDown => LaunchDown,
        FighterAction.LaunchForward => LaunchForward,
        FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise => 1 + random.Next(RushCues),
        FighterAction.Shoot => KiBlast,
        _ => null,
    };
}
