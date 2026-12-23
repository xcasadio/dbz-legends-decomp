namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A fighter started to react to a blow.</summary>
public sealed record ReactionStarted(float Time, int Fighter, FighterReaction Reaction) : IBattleEvent;
