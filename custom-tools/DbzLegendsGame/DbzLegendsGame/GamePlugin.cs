using CasaEngine.Engine.Plugins;
using CasaEngine.Framework.Application;
using DbzLegendsGame.Battle;

namespace DbzLegendsGame;

/// <summary>
/// Makes the assembly a gameplay plugin of the engine, which finds the scripts and the screens by itself. The plugin declares
/// the types of the data documents, so the engine forgets them before it loads the assembly again.
/// </summary>
public sealed class GamePlugin : IPluginWithContext
{
    public void Initialize() => BattleCollision.Register(GameSettings.PhysicsEngineSettings.CollisionProfiles);

    public void Initialize(PluginContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        Initialize();
        BattleData.Register(context.TypedDataSchemas);
    }
}
