using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;
using Xunit;

namespace DbzLegendsGame.Tests;

public class TeamSelectionTests
{
    private const double Frame = 1 / 60.0;

    // SELECT.EXE: 13 pictures, then every 5, at 59.826 pictures a second (docs/VS_SELECT_STUDY.md, 2).
    private static readonly HeldRepeat Repeat = new(13 / 59.826, 5 / 59.826);
    private static readonly int[] Fighters = [10, 20, 30, 40, 50, 60, 70, 80];

    private static readonly TeamSelectionInput None = default;
    private static readonly TeamSelectionInput Left = new() { Left = true };
    private static readonly TeamSelectionInput Right = new() { Right = true };
    private static readonly TeamSelectionInput Up = new() { Up = true };
    private static readonly TeamSelectionInput Down = new() { Down = true };
    private static readonly TeamSelectionInput Confirm = new() { Confirm = true };
    private static readonly TeamSelectionInput Cancel = new() { Cancel = true };

    [Fact]
    public void TheCursorStopsAtBothEnds()
    {
        TeamSelection selection = Create(VsMode.PlayerVsPlayer);
        Tap(selection, Left);
        Assert.Equal(0, selection.CursorOf(BattleSide.Team1));

        for (int i = 0; i < 5; i++)
            Tap(selection, Right);

        Assert.Equal(TeamSelection.ConfirmColumn, selection.CursorOf(BattleSide.Team1));
        Assert.Equal(0, selection.CursorOf(BattleSide.Team2));
    }

    [Fact]
    public void TheListLoopsThroughTheEmptyPlace()
    {
        TeamSelection selection = Create(VsMode.PlayerVsPlayer);
        Tap(selection, Up);
        Assert.Equal(80, selection.Places[0]);
        Tap(selection, Down);
        Assert.Equal(TeamSelection.Empty, selection.Places[0]);
        Tap(selection, Down);
        Assert.Equal(10, selection.Places[0]);
    }

    [Fact]
    public void AFighterAlreadyChosenIsSkipped()
    {
        TeamSelection selection = Create(VsMode.PlayerVsPlayer, [10, 0, 0, 20, 30, 0]);
        Tap(selection, Right);
        Tap(selection, Down);
        Assert.Equal(40, selection.Places[1]);
        Tap(selection, Up);
        Assert.Equal(TeamSelection.Empty, selection.Places[1]);
    }

    [Fact]
    public void TwoPlayersNeverGetTheSameFighter()
    {
        TeamSelection selection = Create(VsMode.PlayerVsPlayer);
        Tap(selection, Down, Down);
        Assert.Equal([10, 0, 0, 20, 0, 0], selection.Places);
    }

    [Fact]
    public void NothingIsChosenOnTheConfirmColumn()
    {
        TeamSelection selection = AtConfirm(VsMode.PlayerVsPlayer, [10, 0, 0, 0, 0, 0]);
        Tap(selection, Down);
        Assert.Equal([10, 0, 0, 0, 0, 0], selection.Places);
    }

    [Fact]
    public void ATeamNeedsOneFighterAndTheConfirmColumn()
    {
        TeamSelection empty = AtConfirm(VsMode.PlayerVsPlayer);
        Tap(empty, Confirm);
        Assert.False(empty.IsConfirmed(BattleSide.Team1));

        TeamSelection one = Create(VsMode.PlayerVsPlayer, [0, 10, 0, 0, 0, 0]);
        Tap(one, Confirm);
        Assert.False(one.IsConfirmed(BattleSide.Team1));
        for (int i = 0; i < 3; i++)
            Tap(one, Right);
        Tap(one, Confirm);
        Assert.True(one.IsConfirmed(BattleSide.Team1));
        Assert.Equal(TeamSelectionState.Choosing, one.State);
    }

    [Fact]
    public void EachPlayerDirectsOnlyTheirTeam()
    {
        TeamSelection selection = Create(VsMode.PlayerVsPlayer);
        Tap(selection, Right, Down);
        Assert.Equal(1, selection.CursorOf(BattleSide.Team1));
        Assert.Equal(0, selection.CursorOf(BattleSide.Team2));
        Assert.Equal([0, 0, 0, 10, 0, 0], selection.Places);
    }

    [Fact]
    public void APlayerTakesBackOnlyTheirOwnConfirmation()
    {
        TeamSelection selection = AtConfirm(VsMode.PlayerVsPlayer, [10, 0, 0, 20, 0, 0]);
        Tap(selection, None, Confirm);
        Assert.False(selection.IsActive(BattleSide.Team2));

        Tap(selection, None, Left);
        Assert.Equal(TeamSelection.ConfirmColumn, selection.CursorOf(BattleSide.Team2));
        Tap(selection, Cancel);
        Assert.True(selection.IsConfirmed(BattleSide.Team2));
        Assert.Equal(TeamSelectionState.Choosing, selection.State);

        Tap(selection, None, Cancel);
        Assert.True(selection.IsActive(BattleSide.Team2));
        Assert.Equal(TeamSelectionState.Choosing, selection.State);
        Tap(selection, None, Cancel);
        Assert.Equal(TeamSelectionState.Cancelled, selection.State);
    }

    [Theory]
    [InlineData(VsMode.PlayerVsAi)]
    [InlineData(VsMode.AiVsAi)]
    public void Player1FillsBothTeamsAgainstTheAi(VsMode mode)
    {
        TeamSelection selection = Create(mode, [10, 0, 0, 0, 0, 0]);
        Tap(selection, None, Down);
        Assert.Equal([10, 0, 0, 0, 0, 0], selection.Places);
        for (int i = 0; i < 3; i++)
            Tap(selection, Right);
        Tap(selection, Confirm);
        Assert.True(selection.IsActive(BattleSide.Team2));
        Assert.False(selection.IsActive(BattleSide.Team1));

        Tap(selection, Down);
        Assert.Equal([10, 0, 0, 20, 0, 0], selection.Places);
        Tap(selection, Cancel);
        Assert.True(selection.IsActive(BattleSide.Team1));
        Assert.Equal(TeamSelection.ConfirmColumn, selection.CursorOf(BattleSide.Team1));

        Tap(selection, Confirm);
        for (int i = 0; i < 3; i++)
            Tap(selection, Right);
        Tap(selection, Confirm);
        Assert.Equal(TeamSelectionState.Confirmed, selection.State);
    }

    [Fact]
    public void CancelOnTheFirstTeamLeavesTheScreen()
    {
        TeamSelection selection = Create(VsMode.PlayerVsAi);
        Tap(selection, None, Cancel);
        Assert.Equal(TeamSelectionState.Choosing, selection.State);
        Tap(selection, Cancel);
        Assert.Equal(TeamSelectionState.Cancelled, selection.State);
    }

    [Fact]
    public void NothingChangesOnceBothTeamsAreConfirmed()
    {
        TeamSelection selection = AtConfirm(VsMode.PlayerVsPlayer, [10, 0, 0, 20, 0, 0]);
        Tap(selection, Confirm, Confirm);
        Tap(selection, Cancel, Cancel);
        Tap(selection, Left, Down);
        Assert.Equal(TeamSelectionState.Confirmed, selection.State);
        Assert.Equal(TeamSelection.ConfirmColumn, selection.CursorOf(BattleSide.Team1));
        Assert.Equal([10, 0, 0, 20, 0, 0], selection.Places);
    }

    [Fact]
    public void ThePlacesOfTheLastVisitComeBackUnconfirmed()
    {
        TeamSelection selection = Create(VsMode.AiVsAi, [10, 20, 0, 0, 0, 30]);
        Assert.Equal([10, 20, 0, 0, 0, 30], selection.Places);
        Assert.False(selection.IsConfirmed(BattleSide.Team1));
        Assert.False(selection.IsConfirmed(BattleSide.Team2));
    }

    [Theory]
    [InlineData(new[] { 10, 10, 0, 0, 0, 0 })]
    [InlineData(new[] { 11, 0, 0, 0, 0, 0 })]
    [InlineData(new[] { 10 })]
    public void WrongPlacesAreRefused(int[] places) => Assert.Throws<ArgumentException>(() => Create(VsMode.AiVsAi, places));

    // The press, then one step after 0.217 s and one every 0.084 s: 0.970 s is the last before one second.
    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void AHeldDirectionRepeatsTheSameWayAtEveryFrameRate(int rate)
    {
        int[] many = Enumerable.Range(1, 35).ToArray();
        var selection = new TeamSelection(VsMode.PlayerVsPlayer, many, Repeat);
        for (int i = 0; i < rate; i++)
            selection.Update(Down, None, 1.0 / rate);
        selection.Update(None, None, 1.0 / rate);

        Assert.Equal(1 + 10, selection.Places[0]);
    }

    // The orders change at times that are updates of the three rates.
    [Fact]
    public void TheSameOrdersGiveTheSameTeamsAtEveryFrameRate()
    {
        (TeamSelectionInput Player1, TeamSelectionInput Player2, int Sixths)[] orders =
        [
            (Down, Up, 5), (Right, Down, 1), (Down, Down, 7), (None, Right, 1), (Up, Up, 4), (Right, None, 3), (None, Right, 6),
        ];
        var results = new List<string>();
        foreach (int rate in new[] { 30, 60, 144 })
        {
            var selection = new TeamSelection(VsMode.PlayerVsPlayer, Enumerable.Range(1, 35).ToArray(), Repeat);
            foreach (var (player1, player2, sixths) in orders)
            {
                for (int i = 0; i < sixths * rate / 6; i++)
                    selection.Update(player1, player2, 1.0 / rate);
            }

            selection.Update(None, None, 1.0 / rate);
            results.Add($"{string.Join(" ", selection.Places)} / {selection.CursorOf(BattleSide.Team1)} {selection.CursorOf(BattleSide.Team2)}");
        }

        Assert.Single(results.Distinct());
    }

    [Fact]
    public void ALongUpdateLosesNoStep()
    {
        TeamSelection selection = new(VsMode.PlayerVsPlayer, Enumerable.Range(1, 35).ToArray(), Repeat);
        selection.Update(Down, None, Frame);
        selection.Update(Down, None, 1);
        Assert.Equal(1 + 10, selection.Places[0]);
    }

    private static TeamSelection Create(VsMode mode, int[]? places = null) => new(mode, Fighters, Repeat, places);

    private static TeamSelection AtConfirm(VsMode mode, int[]? places = null)
    {
        TeamSelection selection = Create(mode, places);
        for (int i = 0; i < 3; i++)
            Tap(selection, Right, Right);
        return selection;
    }

    private static void Tap(TeamSelection selection, TeamSelectionInput player1, TeamSelectionInput player2 = default)
    {
        selection.Update(player1, player2, Frame);
        selection.Update(None, None, Frame);
    }
}
