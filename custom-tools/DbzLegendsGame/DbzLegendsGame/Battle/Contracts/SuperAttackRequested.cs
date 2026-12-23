namespace DbzLegendsGame.Battle.Contracts;

/// <summary>POWER BALANCE is full: the scene of the super attack starts. All the fighters are suspended until
/// <see cref="SuperAttackFinished"/>.</summary>
public sealed record SuperAttackRequested(float Time, int Attacker, int Target) : IBattleEvent;
