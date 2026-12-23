using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The worlds the game goes to by name, as the asset catalog writes them.</summary>
public static class GameWorlds
{
    /// <summary>The choice of the fighters, after a battle.</summary>
    public const string VsSelect = "VsSelect.world";

    /// <summary>The mode menu, after a battle.</summary>
    public const string ModeSelect = "ModeSelect.world";

    public const string BattleResult = "BattleResult.world";

    /// <summary>The world of the battles of an arena. The catalog compares names as text and writes the separator of the system:
    /// another separator finds nothing.</summary>
    /// <param name="arena">The number of the arena, from 1.</param>
    public static string OfArena(int arena)
    {
        if (arena is < 1 or > BattleConfiguration.ArenaCount)
            throw new ArgumentOutOfRangeException(nameof(arena), arena, $"The arenas go from 1 to {BattleConfiguration.ArenaCount}.");
        return Path.Combine("Arenas", $"arena-{arena}.world");
    }
}
