using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using Xunit;

namespace DbzLegendsGame.Tests;

public class VsBattleTests
{
    [Theory]
    [InlineData(VsMode.PlayerVsPlayer, BattleController.Player1, BattleController.Player2)]
    [InlineData(VsMode.PlayerVsAi, BattleController.Player1, BattleController.Ai)]
    [InlineData(VsMode.AiVsAi, BattleController.Ai, BattleController.Ai)]
    public void EveryTeamSizeGivesABattle(VsMode mode, BattleController first, BattleController second)
    {
        for (int size1 = 1; size1 <= 3; size1++)
        {
            for (int size2 = 1; size2 <= 3; size2++)
            {
                int[] team1 = Enumerable.Range(1, size1).ToArray(), team2 = Enumerable.Range(4, size2).ToArray();
                BattleConfiguration battle = VsBattle.Create(mode, [.. Fill(team1), .. Fill(team2)], BattleDifficulty.Super, new Random(1));

                Assert.Equal(new BattleTeam(first, team1), battle.Team1);
                Assert.Equal(new BattleTeam(second, team2), battle.Team2);
                Assert.Equal(BattleDifficulty.Super, battle.Difficulty);
            }
        }
    }

    [Fact]
    public void EmptyPlacesAreLeftOut()
        => Assert.Equal([7, 3], VsBattle.Create(VsMode.PlayerVsAi, [7, 0, 3, 0, 0, 1], BattleDifficulty.Normal, new Random(1)).Team1.Fighters);

    [Fact]
    public void AnEmptyTeamIsRefused()
        => Assert.Throws<ArgumentException>(() => VsBattle.Create(VsMode.PlayerVsAi, [0, 0, 0, 1, 0, 0], BattleDifficulty.Normal, new Random(1)));

    [Fact]
    public void EveryArenaHasTheSameChance()
    {
        var random = new Random(20261223);
        var draws = Enumerable.Range(0, 8000)
            .Select(_ => VsBattle.Create(VsMode.AiVsAi, [1, 0, 0, 2, 0, 0], BattleDifficulty.Normal, random).Arena)
            .CountBy(arena => arena).ToDictionary();

        Assert.Equal(Enumerable.Range(1, 8), draws.Keys.Order());
        Assert.All(draws.Values, count => Assert.InRange(count, 850, 1150));
    }

    internal static BattleConfiguration At(BattleConfiguration battle, int arena)
        => BattleConfiguration.Create(battle.Team1, battle.Team2, arena, battle.Difficulty);

    private static int[] Fill(int[] team) => [.. team, .. new int[3 - team.Length]];
}
