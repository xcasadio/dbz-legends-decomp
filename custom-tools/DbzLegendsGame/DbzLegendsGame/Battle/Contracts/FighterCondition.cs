namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What prevents a fighter from acting.</summary>
public enum FighterCondition
{
    Able,
    Exhausted,
    HitByStrike,
    HitByShot,
    HitByLaunch,
    HitByRush,
    GettingUp,
    Defeated,

    /// <summary>Stunned at the end of a chain, or after it was thrown against the stage.</summary>
    Dizzy,
}
