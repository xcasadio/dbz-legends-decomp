namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A fighter was asked for an action.</summary>
public sealed record OrderRequested(float Time, int Fighter, FighterAction Action, bool IsAccepted) : IBattleEvent;
