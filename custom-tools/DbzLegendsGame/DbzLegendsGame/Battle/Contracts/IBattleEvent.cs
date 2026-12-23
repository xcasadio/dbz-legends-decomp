using CasaEngine.Framework.Gameplay;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>Something that happened in the battle, published once on the events of the world. The fighters are named by their
/// seat.</summary>
public interface IBattleEvent : IGameplayEvent
{
    /// <summary>When it happened, in seconds of battle.</summary>
    float Time { get; }
}
