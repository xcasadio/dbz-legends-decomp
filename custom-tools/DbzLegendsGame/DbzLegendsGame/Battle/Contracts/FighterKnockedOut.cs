namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The health of a fighter reached 0. Sent once for each fighter.</summary>
public sealed record FighterKnockedOut(float Time, int Fighter) : IBattleEvent;
