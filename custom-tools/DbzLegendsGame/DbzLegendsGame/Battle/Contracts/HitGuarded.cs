using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A blow was guarded.</summary>
public sealed record HitGuarded(float Time, int Attacker, int Target, FighterAction Attack, Vector3 Position) : IBattleEvent;
