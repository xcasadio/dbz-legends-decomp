namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What a fighter is doing.</summary>
/// <param name="Changes">Grows each time the fighter starts an action or gets a condition, even the same as before.</param>
/// <param name="IsCombo">The attack follows another one that hit.</param>
public readonly record struct FighterStatus(FighterAction Action, FighterCondition Condition, int Changes, bool IsCombo = false)
{
    public bool IsLaunching => Condition == FighterCondition.Able && Action is FighterAction.LaunchUp or FighterAction.LaunchDown or FighterAction.LaunchForward;

    public bool IsRushing => Condition == FighterCondition.Able && Action is FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise;

    public bool IsAttacking => IsLaunching || IsRushing
                               || (Condition == FighterCondition.Able && Action is FighterAction.Strike or FighterAction.Shoot or FighterAction.Chase);
}
