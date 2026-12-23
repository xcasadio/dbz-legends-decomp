using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A blow that touches a fighter, before the rules decide what it does.</summary>
/// <param name="Attacker">The seat of the attacker.</param>
/// <param name="Target">The seat of the fighter it touches.</param>
/// <param name="Attack">The attack; <see cref="FighterAction.Shoot"/> for a ki blast.</param>
/// <param name="Position">Where it touches.</param>
/// <param name="Power">The power of a ki blast. The other attacks take theirs from the data of the fighter.</param>
/// <param name="IsChained">The attack follows another one that hit.</param>
/// <param name="Time">When it touches, in seconds of battle.</param>
public readonly record struct HitRequest(int Attacker, int Target, FighterAction Attack, Vector3 Position, float Time, bool IsChained = false, float Power = 1);
