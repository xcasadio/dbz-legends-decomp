using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public class BattleRosterTests
{
    private static int[] Targets(BattleRoster roster) => Enumerable.Range(0, 6).Select(roster.TargetOf).ToArray();

    [Fact]
    public void A_battle_starts_with_the_first_fighters_and_each_one_faces_the_same_place()
    {
        var roster = new BattleRoster(BattleValues.Battle());

        Assert.Equal((0, 3), (roster.ActiveOf(BattleSide.Team1), roster.ActiveOf(BattleSide.Team2)));
        Assert.Equal([3, 4, 5, 0, 1, 2], Targets(roster));
        Assert.Equal([1, 2, 3, 11, 12, 13], Enumerable.Range(0, 6).Select(roster.CharacterOf));
    }

    [Fact]
    public void An_empty_place_does_not_exist_and_the_one_in_front_faces_the_first_opponent()
    {
        var roster = new BattleRoster(BattleValues.Battle(team1: 2));

        Assert.False(roster.IsPresent(2));
        Assert.Equal((2, 3), (roster.StandingCount(BattleSide.Team1), roster.StandingCount(BattleSide.Team2)));
        Assert.Equal(0, roster.TargetOf(5));
        Assert.Throws<ArgumentException>(() => roster.CharacterOf(2));
    }

    [Fact]
    public void The_active_fighter_and_its_target_change_in_a_loop_in_both_ways()
    {
        var roster = new BattleRoster(BattleValues.Battle());

        Assert.True(roster.ChangeActive(BattleSide.Team1, 1));
        Assert.True(roster.ChangeTarget(BattleSide.Team1, 1));
        Assert.Equal((1, 5), (roster.ActiveOf(BattleSide.Team1), roster.TargetOf(1)));

        roster.ChangeActive(BattleSide.Team1, 1);
        roster.ChangeActive(BattleSide.Team1, 1);
        Assert.Equal(0, roster.ActiveOf(BattleSide.Team1));
        roster.ChangeActive(BattleSide.Team1, -1);
        roster.ChangeTarget(BattleSide.Team1, 1);
        Assert.Equal((2, 3), (roster.ActiveOf(BattleSide.Team1), roster.TargetOf(2)));

        roster.ChangeActive(BattleSide.Team2, -1);
        roster.ChangeTarget(BattleSide.Team2, -1);
        Assert.Equal((5, 1), (roster.ActiveOf(BattleSide.Team2), roster.TargetOf(5)));
    }

    [Fact]
    public void A_fighter_keeps_its_target_while_it_is_not_active()
    {
        var roster = new BattleRoster(BattleValues.Battle());
        roster.ChangeTarget(BattleSide.Team1, -1);

        roster.ChangeActive(BattleSide.Team1, 1);
        roster.ChangeActive(BattleSide.Team2, 1);
        roster.ChangeActive(BattleSide.Team1, -1);

        Assert.Equal((0, 5), (roster.ActiveOf(BattleSide.Team1), roster.TargetOf(0)));
    }

    [Fact]
    public void The_changes_skip_the_defeated_fighters_and_the_last_one_stays()
    {
        var roster = new BattleRoster(BattleValues.Battle());
        roster.Defeat([1, 4]);

        roster.ChangeActive(BattleSide.Team1, 1);
        Assert.Equal(2, roster.ActiveOf(BattleSide.Team1));
        roster.ChangeTarget(BattleSide.Team1, 1);
        Assert.Equal(3, roster.TargetOf(2));

        roster.Defeat([0, 3]);
        Assert.False(roster.ChangeActive(BattleSide.Team1, 1));
        Assert.False(roster.ChangeActive(BattleSide.Team1, -1));
        Assert.False(roster.ChangeTarget(BattleSide.Team1, 1));
        Assert.Equal((2, 5), (roster.ActiveOf(BattleSide.Team1), roster.TargetOf(2)));
    }

    [Fact]
    public void The_first_teammate_replaces_a_defeated_active_fighter_and_the_opponents_face_it()
    {
        var roster = new BattleRoster(BattleValues.Battle());
        roster.ChangeActive(BattleSide.Team1, 1);
        roster.ChangeActive(BattleSide.Team2, 1);
        roster.ChangeActive(BattleSide.Team2, 1);

        roster.Defeat([1]);

        Assert.Equal(0, roster.ActiveOf(BattleSide.Team1));
        // Seat 4 faced the defeated one, the seats 3 and 5 keep their target.
        Assert.Equal([0, 0, 2], Targets(roster)[3..]);
    }

    [Theory]
    [InlineData(new[] { 0 }, 1)]
    [InlineData(new[] { 0, 1 }, 2)]
    public void The_replacement_is_the_first_one_left(int[] defeated, int active)
    {
        var roster = new BattleRoster(BattleValues.Battle());

        roster.Defeat(defeated);

        Assert.Equal(active, roster.ActiveOf(BattleSide.Team1));
        Assert.All(defeated, seat => Assert.Equal(active, roster.TargetOf(seat + 3)));
    }

    [Fact]
    public void Fighters_that_leave_together_are_not_the_target_of_anyone()
    {
        var roster = new BattleRoster(BattleValues.Battle());

        roster.Defeat([0, 3]);

        Assert.Equal((1, 4), (roster.ActiveOf(BattleSide.Team1), roster.ActiveOf(BattleSide.Team2)));
        Assert.Equal([4, 5], Targets(roster)[1..3]);
        Assert.Equal([1, 2], Targets(roster)[4..]);
    }

    [Fact]
    public void Against_a_player_the_ai_faces_the_same_place_or_else_the_active_fighter()
    {
        var roster = new BattleRoster(BattleValues.Battle(second: BattleController.Ai));
        roster.Defeat([2]);
        Assert.Equal([0, 1, 0], Targets(roster)[3..]);

        // The fighter without anyone in front of it follows the active one.
        roster.ChangeActive(BattleSide.Team1, 1);
        Assert.Equal([0, 1, 1], Targets(roster)[3..]);
    }

    [Fact]
    public void Between_two_ai_teams_the_targets_are_kept()
    {
        var roster = new BattleRoster(BattleValues.Battle(team1: 2, first: BattleController.Ai, second: BattleController.Ai));

        roster.ChangeActive(BattleSide.Team1, 1);

        Assert.Equal([0, 1, 0], Targets(roster)[3..]);
    }
}
