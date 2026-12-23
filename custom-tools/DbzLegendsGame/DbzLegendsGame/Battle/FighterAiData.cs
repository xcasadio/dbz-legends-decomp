namespace DbzLegendsGame.Battle;

/// <summary>Which variant of each habit a fighter has, for every fighter and difficulty.</summary>
public sealed record FighterAiProfileTable
{
    public required IReadOnlyList<FighterAiProfile> Profiles { get; init; }

    /// <param name="difficulty">0 for normal, 1 for super, 2 for potara.</param>
    /// <param name="fighter">The number of the fighter, 1 to 38.</param>
    /// <exception cref="KeyNotFoundException">There is no such profile.</exception>
    public FighterAiProfile Of(int difficulty, int fighter)
        => Profiles.FirstOrDefault(profile => profile.Difficulty == difficulty && profile.Fighter == fighter)
           ?? throw new KeyNotFoundException($"No AI profile for the fighter {fighter} in the difficulty {difficulty}.");
}

/// <summary>The numbers of the variants, from 0, the strongest, to 5. Those of the follow-ups are styles, not strengths.</summary>
public sealed record FighterAiProfile
{
    public required int Difficulty { get; init; }
    public required int Fighter { get; init; }
    public required int Defense { get; init; }
    public required int Reaction { get; init; }
    public required int Aura { get; init; }
    public required int Near { get; init; }
    public required int Medium { get; init; }
    public required int Far { get; init; }
    public required int VeryFar { get; init; }
    public required int Combo { get; init; }
    public required int FollowUp { get; init; }
}

/// <summary>The variants the profiles choose from, and the habits every fighter has while it is alert.</summary>
public sealed record FighterAiVariants
{
    public required IReadOnlyList<FighterAiDefense> Defenses { get; init; }

    /// <summary>How long a fighter with nothing to do waits before it acts.</summary>
    public required IReadOnlyList<float> ReactionSeconds { get; init; }
    public required IReadOnlyList<FighterAiAura> Auras { get; init; }
    public required IReadOnlyList<FighterAiNearRange> Near { get; init; }
    public required IReadOnlyList<FighterAiCloseRange> Medium { get; init; }
    public required IReadOnlyList<FighterAiFarRange> Far { get; init; }
    public required IReadOnlyList<FighterAiFarRange> VeryFar { get; init; }

    /// <summary>The chance to go on after an attack, by length of the combo, from 1; the last one is for longer combos.</summary>
    public required IReadOnlyList<IReadOnlyList<int>> ComboPercents { get; init; }
    public required IReadOnlyList<FighterAiFollowUps> FollowUps { get; init; }
    public required FighterAiHabits Alert { get; init; }

    public FighterAiHabits Of(FighterAiProfile profile) => new()
    {
        Defense = Defenses[profile.Defense],
        ReactionSeconds = ReactionSeconds[profile.Reaction],
        Aura = Auras[profile.Aura],
        Near = Near[profile.Near],
        Medium = Medium[profile.Medium],
        Far = Far[profile.Far],
        VeryFar = VeryFar[profile.VeryFar],
        ComboPercents = ComboPercents[profile.Combo],
        FollowUps = FollowUps[profile.FollowUp],
    };
}

/// <summary>Everything that makes the character of one fighter.</summary>
public sealed record FighterAiHabits
{
    public required FighterAiDefense Defense { get; init; }
    public required float ReactionSeconds { get; init; }
    public required FighterAiAura Aura { get; init; }
    public required FighterAiNearRange Near { get; init; }
    public required FighterAiCloseRange Medium { get; init; }
    public required FighterAiFarRange Far { get; init; }
    public required FighterAiFarRange VeryFar { get; init; }
    public required IReadOnlyList<int> ComboPercents { get; init; }
    public required FighterAiFollowUps FollowUps { get; init; }
}

/// <summary>Against the attacks that throw the fighter.</summary>
public sealed record FighterAiDefense
{
    public required float EvadeDelaySeconds { get; init; }
    public required int EvadePercent { get; init; }
    public required int CounterPercent { get; init; }
}

/// <summary>When to put the aura out, by what the fighter is doing.</summary>
public sealed record FighterAiAura
{
    public required FighterAiAuraLimit Hit { get; init; }
    public required FighterAiAuraLimit Attacking { get; init; }
    public required FighterAiAuraLimit Moving { get; init; }
    public required FighterAiAuraLimit Idle { get; init; }
}

/// <summary>Under this ki, the chance to put the aura out.</summary>
public sealed record FighterAiAuraLimit
{
    public required float Ki { get; init; }
    public required int Percent { get; init; }
}

/// <summary>What to do close to the target. The chances of the attacks and of the moves are parts of 100; the rest is to do
/// nothing.</summary>
public record FighterAiCloseRange
{
    /// <summary>Under this ki, the fighter wants to charge.</summary>
    public required float LowKi { get; init; }

    /// <summary>With a low ki, the chance to go back before charging, and the chance to do it with the aura.</summary>
    public required int RetreatPercent { get; init; }
    public required int RetreatAuraPercent { get; init; }

    /// <summary>The chance to guard while the target attacks.</summary>
    public required int GuardPercent { get; init; }
    public required int LaunchForwardPercent { get; init; }
    public required int LaunchUpPercent { get; init; }
    public required int LaunchDownPercent { get; init; }
    public required int ShotPercent { get; init; }
    public required int ForwardPercent { get; init; }
    public required int BackPercent { get; init; }
    public required float ShotSeconds { get; init; }

    /// <summary>A move lasts at least this time.</summary>
    public required float MoveSeconds { get; init; }
}

/// <summary>What to do within reach of a strike.</summary>
public sealed record FighterAiNearRange : FighterAiCloseRange
{
    public required int StrikePercent { get; init; }

    /// <summary>After a strike that hit: how long to wait, then the chances of each rush.</summary>
    public required float RushDelaySeconds { get; init; }
    public required int RushForwardPercent { get; init; }
    public required int RushClockwisePercent { get; init; }
    public required int RushCounterclockwisePercent { get; init; }
}

/// <summary>What to do far from the target.</summary>
public sealed record FighterAiFarRange
{
    public required float LowKi { get; init; }

    /// <summary>With a low ki, the chance to charge at once.</summary>
    public required int ChargePercent { get; init; }
    public required int ShotPercent { get; init; }
    public required int ForwardPercent { get; init; }
    public required int BackPercent { get; init; }
    public required float ShotSeconds { get; init; }
    public required float MoveSeconds { get; init; }

    /// <summary>From this ki, the chance to go forward with the aura.</summary>
    public required float AuraKi { get; init; }
    public required int AuraPercent { get; init; }
}

/// <summary>The next attack of a combo, by the attack before it.</summary>
public sealed record FighterAiFollowUps
{
    public required FighterAiFollowUp LaunchForward { get; init; }
    public required FighterAiFollowUp LaunchUp { get; init; }
    public required FighterAiFollowUp LaunchDown { get; init; }
    public required FighterAiFollowUp RushForward { get; init; }
    public required FighterAiFollowUp RushClockwise { get; init; }
    public required FighterAiFollowUp RushCounterclockwise { get; init; }
}

/// <summary>Parts of 100; the rest is for the counterclockwise rush.</summary>
public sealed record FighterAiFollowUp
{
    public required int LaunchForwardPercent { get; init; }
    public required int LaunchUpPercent { get; init; }
    public required int LaunchDownPercent { get; init; }
    public required int RushForwardPercent { get; init; }
    public required int RushClockwisePercent { get; init; }
}

/// <summary>The values every fighter driven by the game shares.</summary>
public sealed record FighterAiSettings
{
    /// <summary>Under these distances the target is near, at a medium distance, then far.</summary>
    public required float NearDistance { get; init; }
    public required float MediumDistance { get; init; }
    public required float FarDistance { get; init; }

    /// <summary>From this difference of height, a close target counts as a far one.</summary>
    public required float HeightGap { get; init; }

    /// <summary>The time between two choices of a fighter that is moving, guarding or charging.</summary>
    public required float DecisionSeconds { get; init; }

    /// <summary>A choice that changed nothing is made again after this time.</summary>
    public required float HesitationSeconds { get; init; }
    public required float GuardSeconds { get; init; }

    /// <summary>How long to go back before charging, and the ki that ends the charge.</summary>
    public required float RetreatSeconds { get; init; }
    public required float FullKi { get; init; }

    /// <summary>Under this ki, no evasion and no aura to go back.</summary>
    public required float EvadeKi { get; init; }

    /// <summary>An attacker under this ki is not countered in the difficulties that say so, nor by an alert fighter.</summary>
    public required float CounterAttackerKi { get; init; }

    /// <summary>
    /// Whether the active fighter of a team counters and goes on after a chase when the game drives it. In the original game
    /// it never does, because its code asks a pad nobody holds.
    /// </summary>
    public required bool ActiveFighterCounters { get; init; }

    /// <summary>The spread of the random delay before going on after a launch or a rush that hit; the mean is 1.25 times
    /// longer.</summary>
    public required float FollowUpSpreadSeconds { get; init; }

    /// <summary>The same delay of an alert fighter, which is not random; that of the rush counts from its start.</summary>
    public required float AlertLaunchSeconds { get; init; }
    public required float AlertRushSeconds { get; init; }

    /// <summary>How many of the last actions are remembered, and how many of a kind make a repetition.</summary>
    public required int MemoryLength { get; init; }
    public required int ShotRepeats { get; init; }
    public required int StrikeRepeats { get; init; }
    public required int LaunchRepeats { get; init; }

    /// <summary>How long the fighter stays alert after each kind of repetition.</summary>
    public required float ShotAlertSeconds { get; init; }
    public required float StrikeAlertSeconds { get; init; }
    public required float LaunchAlertSeconds { get; init; }

    /// <summary>How long a fighter hit by somebody else keeps it as its target.</summary>
    public required float RetaliationSeconds { get; init; }

    /// <summary>By difficulty: normal, super, potara.</summary>
    public required IReadOnlyList<FighterAiDifficulty> Difficulties { get; init; }
}

public sealed record FighterAiDifficulty
{
    /// <summary>The chance to become alert because of a repetition. Against repeated launches it is also the chance to evade.</summary>
    public required int AlertPercent { get; init; }

    /// <summary>Added against a launch that a player repeats in combos.</summary>
    public required int EvadeBonus { get; init; }
    public required int CounterBonus { get; init; }

    public required bool SparesTiredAttacker { get; init; }
}
