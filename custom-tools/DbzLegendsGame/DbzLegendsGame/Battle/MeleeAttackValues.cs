using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>One value for each melee attack. A rush has the value of the whole rush.</summary>
public sealed record MeleeAttackValues
{
    public required float Strike { get; init; }
    public required float LaunchUp { get; init; }
    public required float LaunchDown { get; init; }
    public required float LaunchForward { get; init; }
    public required float RushForward { get; init; }
    public required float RushClockwise { get; init; }
    public required float RushCounterclockwise { get; init; }

    public float Of(FighterAction attack) => attack switch
    {
        FighterAction.Strike => Strike,
        FighterAction.LaunchUp => LaunchUp,
        FighterAction.LaunchDown => LaunchDown,
        FighterAction.LaunchForward => LaunchForward,
        FighterAction.RushForward => RushForward,
        FighterAction.RushClockwise => RushClockwise,
        FighterAction.RushCounterclockwise => RushCounterclockwise,
        _ => throw new ArgumentOutOfRangeException(nameof(attack), attack, "This is not a melee attack."),
    };

    internal bool AreAll(Func<float, bool> condition) => condition(Strike) && condition(LaunchUp) && condition(LaunchDown)
        && condition(LaunchForward) && condition(RushForward) && condition(RushClockwise) && condition(RushCounterclockwise);
}
