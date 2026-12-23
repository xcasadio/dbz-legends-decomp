using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The names the game asks for are those the converter writes.</summary>
public class GameNamesTests
{
    [Fact]
    public void The_game_finds_the_world_of_every_arena()
    {
        for (int arena = 1; arena <= BattleConfiguration.ArenaCount; arena++)
            Assert.Equal(BattleArenaWriter.WorldPath(BattleArenaWriter.WorldName(arena)), GameWorlds.OfArena(arena));
    }

    [Fact]
    public void The_game_reads_the_difficulty_setting()
    {
        Assert.Equal(PlayerSettingsWriter.Difficulty, DifficultySetting.Name);
        Assert.Equal(Enum.GetValues<BattleDifficulty>(), PlayerSettingsWriter.Difficulties.Select(DifficultySetting.Parse));
    }
}
