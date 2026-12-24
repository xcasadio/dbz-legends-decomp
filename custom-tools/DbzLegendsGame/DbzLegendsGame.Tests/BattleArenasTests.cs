using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsGame.Tests;

public class BattleArenasTests
{
    // The catalogue of the engine compares the text: on Windows it has a "\".
    [Fact]
    public void The_path_of_a_world_has_the_separator_of_the_catalogue()
    {
        Assert.Equal("Arenas" + Path.DirectorySeparatorChar + "arena-1.world", BattleArenas.WorldPath(1));
        Assert.Equal("arena-8", BattleArenas.WorldName(8));
        Assert.Throws<ArgumentOutOfRangeException>(() => BattleArenas.WorldPath(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => BattleArenas.WorldPath(9));
    }
}
