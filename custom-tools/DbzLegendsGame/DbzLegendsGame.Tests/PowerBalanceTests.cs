using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public class PowerBalanceTests
{
    private readonly PowerBalance _balance = new(BattleValues.Rules);

    [Fact]
    public void Opposite_contributions_cancel()
    {
        _balance.Add(BattleSide.Team1, 666, 3, 3);
        Assert.Equal(666, _balance.Value);
        _balance.Add(BattleSide.Team2, 666, 3, 3);

        Assert.Equal((0f, 0.5f), (_balance.Value, _balance.Team1Part));
    }

    [Theory]
    [InlineData(1, 3, 750)]
    [InlineData(2, 3, 1200)]
    [InlineData(1, 2, 900)]
    [InlineData(1, 1, 600)]
    [InlineData(2, 2, 600)]
    [InlineData(3, 3, 600)]
    [InlineData(3, 1, 600)]
    [InlineData(3, 2, 600)]
    [InlineData(2, 1, 600)]
    public void The_smaller_team_gives_more(int standing, int opponents, float expected)
    {
        _balance.Add(BattleSide.Team1, 600, standing, opponents);
        Assert.Equal(expected, _balance.Value);

        _balance.Reset();
        _balance.Add(BattleSide.Team2, 600, standing, opponents);
        Assert.Equal(-expected, _balance.Value);
    }

    [Theory]
    [InlineData(BattleSide.Team1, 30000, 1)]
    [InlineData(BattleSide.Team2, -30000, 0)]
    public void A_full_gauge_has_a_winner_and_does_not_move_any_more(BattleSide side, float limit, float part)
    {
        _balance.Add(side, 29999, 3, 3);
        Assert.Null(_balance.Winner);
        _balance.Add(side, 500, 3, 3);
        _balance.Add(BattleRoster.Opposite(side), 500, 3, 3);

        Assert.Equal((limit, part, side), (_balance.Value, _balance.Team1Part, _balance.Winner));
        _balance.Reset();
        Assert.Equal((0f, null), (_balance.Value, _balance.Winner));
    }

    [Theory]
    [InlineData(BattleSide.Team1, 15000, 0.75, BattleSide.Team1)]
    [InlineData(BattleSide.Team2, 1200, 0.48, BattleSide.Team2)]
    [InlineData(BattleSide.Team1, 0, 0.5, BattleSide.Team1)]
    public void The_gauge_favours_the_team_it_goes_to(BattleSide side, float amount, double part, BattleSide favoured)
    {
        _balance.Add(side, amount, 3, 3);

        Assert.Equal(part, _balance.Team1Part, 5);
        Assert.Equal(favoured, _balance.Favoured);
    }
}
