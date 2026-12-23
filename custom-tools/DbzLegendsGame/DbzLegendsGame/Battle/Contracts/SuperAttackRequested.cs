using CasaEngine.Framework.Gameplay;

namespace DbzLegendsGame.Battle;

/// <summary>POWER BALANCE is full: the scene of the super attack starts. All the fighters are suspended until
/// <see cref="SuperAttackFinished"/>.</summary>
/// <param name="Attacker">The place of a fighter, from 0 to 5.</param>
/// <param name="Target">The place of a fighter, from 0 to 5.</param>
/// <param name="Time">In seconds of battle.</param>
public sealed record SuperAttackRequested(int Attacker, int Target, float Time) : IGameplayEvent;
