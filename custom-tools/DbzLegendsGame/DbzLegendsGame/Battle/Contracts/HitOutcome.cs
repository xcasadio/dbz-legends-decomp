namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What became of a blow.</summary>
public enum HitOutcome
{
    /// <summary>The target cannot be hit now.</summary>
    Ignored,
    Guarded,
    Countered,
    Landed,
}
