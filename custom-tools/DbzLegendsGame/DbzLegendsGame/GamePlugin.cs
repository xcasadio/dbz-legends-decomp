using CasaEngine.Engine.Plugins;

namespace DbzLegendsGame;

/// <summary>
/// Makes the assembly a gameplay plugin of the engine. It has nothing to set up: the engine finds the scripts by itself, and
/// the data schemas belong to a content manager (<see cref="Battle.BattleData.Register"/>).
/// </summary>
public sealed class GamePlugin : IPlugin
{
    public void Initialize()
    {
    }
}
