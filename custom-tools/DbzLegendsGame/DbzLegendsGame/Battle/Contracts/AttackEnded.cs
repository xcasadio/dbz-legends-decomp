namespace DbzLegendsGame.Battle.Contracts;

/// <summary>An attack ended, by itself or because the fighter was hit.</summary>
public sealed record AttackEnded(float Time, int Fighter, FighterAction Attack, bool IsChained) : IBattleEvent;
