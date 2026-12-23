namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The end of a battle. There is no draw.</summary>
public sealed record BattleResult(BattleSide Winner, BattleConfiguration Configuration);
