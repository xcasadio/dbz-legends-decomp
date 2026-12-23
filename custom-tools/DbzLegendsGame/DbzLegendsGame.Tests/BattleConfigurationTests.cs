using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public class BattleConfigurationTests
{
    private static readonly int[] Three = [1, 2, 3];
    private static readonly int[] Others = [4, 5, 6];

    [Fact]
    public void TheContentOfTheTeamsMakesTheEquality()
    {
        BattleConfiguration first = Create(Three, Others);
        BattleConfiguration second = Create([.. Three], [.. Others]);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, Create([1, 3, 2], Others));
        Assert.Equal(new BattleResult(BattleSide.Team2, first), new BattleResult(BattleSide.Team2, second));
    }

    [Fact]
    public void AConfigurationKeepsItsOwnTeams()
    {
        int[] fighters = [1, 2, 3];
        BattleConfiguration configuration = Create(fighters, Others);

        fighters[0] = 9;

        Assert.Equal(Three, configuration.Team1.Fighters);
        Assert.Same(configuration.Team2, configuration.TeamOf(BattleSide.Team2));
    }

    [Theory]
    [InlineData(new int[0], new[] { 4 }, "team1")]
    [InlineData(new[] { 1 }, new int[0], "team2")]
    [InlineData(new[] { 1, 2, 3, 7 }, new[] { 4 }, "team1")]
    [InlineData(new[] { 1, 0, 3 }, new[] { 4 }, "character 0")]
    [InlineData(new[] { 1 }, new[] { 39 }, "character 39")]
    [InlineData(new[] { 1, 1 }, new[] { 4 }, "character 1")]
    [InlineData(new[] { 1, 2 }, new[] { 4, 2 }, "character 2")]
    public void WrongTeamsAreRefused(int[] team1, int[] team2, string named)
        => Assert.Contains(named, Assert.Throws<ArgumentException>(() => Create(team1, team2)).Message);

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void AnUnknownArenaIsRefused(int arena)
        => Assert.Contains($"arena {arena}", Assert.Throws<ArgumentException>(() => Create(Three, Others, arena)).Message);

    [Fact]
    public void OnePlayerCannotDirectBothTeams()
    {
        var team1 = new BattleTeam(BattleController.Player1, Three);
        var team2 = new BattleTeam(BattleController.Player1, Others);

        Assert.Throws<ArgumentException>(() => BattleConfiguration.Create(team1, team2, 1, BattleDifficulty.Normal));
    }

    [Fact]
    public void TheAiCanDirectBothTeams()
    {
        var team1 = new BattleTeam(BattleController.Ai, Three);
        var team2 = new BattleTeam(BattleController.Ai, Others);

        Assert.Equal(8, BattleConfiguration.Create(team1, team2, 8, BattleDifficulty.Potara).Arena);
    }

    [Fact]
    public void TheSessionStartsWithTheDefaultBattle()
    {
        BattleConfiguration byDefault = Create(Three, Others);
        BattleConfiguration chosen = Create(Others, Three);
        var session = new GameSession(byDefault);
        Assert.Same(byDefault, session.Configuration);
        Assert.Null(session.LastResult);

        session.SetConfiguration(chosen);
        session.SetResult(new BattleResult(BattleSide.Team1, chosen));

        Assert.Same(chosen, session.Configuration);
        Assert.Equal(BattleSide.Team1, session.LastResult!.Winner);
    }

    private static BattleConfiguration Create(int[] team1, int[] team2, int arena = 1)
        => BattleConfiguration.Create(
            new BattleTeam(BattleController.Player1, team1), new BattleTeam(BattleController.Ai, team2), arena, BattleDifficulty.Normal);
}
