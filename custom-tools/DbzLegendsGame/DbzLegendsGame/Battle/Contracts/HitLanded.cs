using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A blow landed. A rush sends one for each of its blows.</summary>
/// <param name="Reaction"><see cref="FighterReaction.None"/> when the target goes on with its action.</param>
/// <param name="Combo">The combo counter of the attacker after the blow.</param>
public sealed record HitLanded(float Time, int Attacker, int Target, FighterAction Attack, FighterReaction Reaction, Vector3 Position, int Combo) : IBattleEvent;
