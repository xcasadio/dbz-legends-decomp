using CasaEngine.Framework.Gameplay;

namespace DbzLegendsGame.Battle;

/// <summary>The scene of the super attack is over, and its damage already applied.</summary>
/// <param name="Time">In seconds of battle.</param>
public sealed record SuperAttackFinished(float Time) : IGameplayEvent;
