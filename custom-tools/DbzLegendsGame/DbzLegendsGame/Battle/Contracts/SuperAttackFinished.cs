namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The scene of the super attack is over, and its damage already applied.</summary>
public sealed record SuperAttackFinished(float Time) : IBattleEvent;
