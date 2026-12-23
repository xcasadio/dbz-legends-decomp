namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A reaction ended, or another one took its place.</summary>
public sealed record ReactionEnded(float Time, int Fighter, FighterReaction Reaction) : IBattleEvent;
