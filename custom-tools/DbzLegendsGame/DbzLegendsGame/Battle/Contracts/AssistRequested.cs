namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A fighter that is hit calls a teammate.</summary>
public sealed record AssistRequested(float Time, int Fighter) : IBattleEvent;
