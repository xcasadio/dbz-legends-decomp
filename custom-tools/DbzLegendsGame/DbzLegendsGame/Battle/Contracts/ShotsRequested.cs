namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A fighter released its shots.</summary>
/// <param name="Charge">From 0 to 1.</param>
public sealed record ShotsRequested(float Time, int Fighter, float Charge, int Shots) : IBattleEvent;
