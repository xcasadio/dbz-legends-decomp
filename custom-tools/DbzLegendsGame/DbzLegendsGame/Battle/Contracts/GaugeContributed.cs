namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A blow pushed POWER BALANCE to the side of a fighter.</summary>
public sealed record GaugeContributed(float Time, int Fighter, float Amount) : IBattleEvent;
