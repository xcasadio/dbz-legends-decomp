using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using Xunit;

namespace DbzLegendsGame.Tests;

public class DifficultySettingTests
{
    [Theory]
    [InlineData("normal", BattleDifficulty.Normal)]
    [InlineData("super", BattleDifficulty.Super)]
    [InlineData("potara", BattleDifficulty.Potara)]
    public void TheSettingNamesTheDifficulty(string value, BattleDifficulty difficulty) => Assert.Equal(difficulty, DifficultySetting.Parse(value));

    [Fact]
    public void AnUnknownDifficultyIsRefused()
        => Assert.Contains("'hard'", Assert.Throws<ArgumentException>(() => DifficultySetting.Parse("hard")).Message);
}
