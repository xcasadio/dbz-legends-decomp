using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A launch was countered. Its target attacks in return.</summary>
public sealed record HitCountered(float Time, int Attacker, int Target, FighterAction Attack, Vector3 Position) : IBattleEvent;
