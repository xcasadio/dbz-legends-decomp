using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Where the arenas are in the project. The converter writes them there and the game opens them.</summary>
public static class BattleArenas
{
    public const string Directory = "Arenas";

    /// <summary>The name of the world of an arena.</summary>
    /// <param name="arena">The number of the arena, from 1.</param>
    public static string WorldName(int arena)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(arena, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arena, BattleConfiguration.ArenaCount);
        return $"arena-{arena}";
    }

    /// <summary>What to give to <c>GameManager.SetWorldToLoad</c>. The catalogue finds a world by the exact text of its path,
    /// written with the separator of the system: a path with "/" is not found on Windows.</summary>
    /// <param name="arena">The number of the arena, from 1.</param>
    public static string WorldPath(int arena) => Path.Combine(Directory, WorldName(arena) + ".world");
}
