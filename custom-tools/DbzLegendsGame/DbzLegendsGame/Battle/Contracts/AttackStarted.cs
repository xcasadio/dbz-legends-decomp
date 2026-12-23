namespace DbzLegendsGame.Battle.Contracts;

/// <summary>An attack started.</summary>
/// <param name="IsChained">It follows another one that hit.</param>
public sealed record AttackStarted(float Time, int Fighter, FighterAction Attack, bool IsChained) : IBattleEvent;
