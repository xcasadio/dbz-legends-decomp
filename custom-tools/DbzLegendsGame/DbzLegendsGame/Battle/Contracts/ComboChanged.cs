namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The combo counter of a fighter changed; 0 at the end of a combo.</summary>
public sealed record ComboChanged(float Time, int Fighter, int Combo) : IBattleEvent;
