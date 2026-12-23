namespace DbzLegendsGame.Battle;

/// <summary>The menu worlds the game goes to by name, as the asset catalog writes them. The arenas are in <see cref="BattleArenas"/>.</summary>
public static class GameWorlds
{
    /// <summary>The choice of the fighters, after a battle.</summary>
    public const string VsSelect = "VsSelect.world";

    /// <summary>The mode menu, after a battle.</summary>
    public const string ModeSelect = "ModeSelect.world";

    public const string BattleResult = "BattleResult.world";

    /// <summary>The world of the battles of an arena.</summary>
    /// <param name="arena">The number of the arena, from 1.</param>
    public static string OfArena(int arena) => BattleArenas.WorldPath(arena);
}
