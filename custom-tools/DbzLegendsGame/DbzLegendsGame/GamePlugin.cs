using CasaEngine.Engine.Plugins;
using CasaEngine.Framework.Application;
using DbzLegendsGame.Battle;

namespace DbzLegendsGame;

/// <summary>
/// Makes the assembly a gameplay plugin of the engine. The engine finds the scripts by itself, and the data schemas belong to
/// a content manager (<see cref="BattleData.Register"/>).
/// </summary>
public sealed class GamePlugin : IPlugin
{
    public void Initialize() => BattleCollision.Register(GameSettings.PhysicsEngineSettings.CollisionProfiles);
}
