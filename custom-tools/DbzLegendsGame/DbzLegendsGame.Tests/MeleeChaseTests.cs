using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;
using static DbzLegendsGame.Tests.MeleeArena;

namespace DbzLegendsGame.Tests;

public sealed class MeleeChaseTests
{
    public static TheoryData<int> Rates => [.. FlightValues.Rates];

    private static MeleeArena LaunchUp(int rate)
    {
        MeleeArena arena = new(rate, 150);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.HitByLaunch);
        return arena;
    }

    private static MeleeArena Chase(int rate, FighterAction? followUp)
    {
        MeleeArena arena = LaunchUp(rate);
        arena.Attack(Player, FighterAction.Chase);
        arena.Update();
        Assert.Equal(FighterAction.Chase, arena[Player].Status.Action);
        if (followUp is { } attack)
            arena.Attack(Player, attack);
        arena.RunUntil(() => arena[Player].Status.Action != FighterAction.Chase);
        return arena;
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_chase_ends_near_the_opponent(int rate)
    {
        MeleeArena arena = Chase(rate, null);

        Assert.InRange(Vector3.Distance(arena[Player].Position, arena[Rival].Position), 60, 102 + MeleeValues.Settings.Reactions.LaunchSpeed / rate);
        Assert.Equal(FighterAction.Stay, arena[Player].Status.Action);
        Assert.Equal(0, arena[Player].Combo);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Launch_chase_and_rush_count_two(int rate)
    {
        MeleeArena arena = Chase(rate, FighterAction.RushForward);
        Assert.Equal(FighterAction.RushForward, arena[Player].Status.Action);
        Assert.True(arena[Player].Status.IsCombo);

        arena.RunUntil(() => arena[Player].Combo > 0);
        Assert.Equal(2, arena[Player].Combo);
        arena.RunUntilFree(Player);
        Assert.Equal(2, arena[Player].Combo);
        Assert.Equal(51, arena.Of<HitLanded>().Count());
        float end = arena.RunUntil(() => arena[Player].Combo == 0);

        Assert.InRange(end, 1.0f, 1.06f + 2f / rate);
        Assert.Equal([2, 0], arena.Of<ComboChanged>().Select(change => change.Combo));
        ReactionStarted dizzy = arena.Of<ReactionStarted>().Single(item => item.Reaction == FighterReaction.Dizzy);
        ReactionEnded over = arena.Of<ReactionEnded>().Single(item => item.Reaction == FighterReaction.Dizzy);
        Assert.InRange(over.Time - dizzy.Time, 0.60f, 0.61f + 2f / rate);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_launch_leaves_a_rush_and_can_be_chased_again(int rate)
    {
        MeleeArena arena = Chase(rate, FighterAction.RushForward);
        arena.Run(0.5);

        arena.Attack(Player, FighterAction.LaunchForward);
        arena.RunUntil(() => arena[Player].Combo == 3);
        arena.Attack(Player, FighterAction.Chase);
        arena.Update();

        Assert.Equal(FighterAction.Chase, arena[Player].Status.Action);
        Assert.Equal(FighterCondition.HitByLaunch, arena[Rival].Status.Condition);
    }

    [Fact]
    public void Another_direction_gives_the_chase_up()
    {
        MeleeArena arena = LaunchUp(60);

        arena.Give(Player, new FighterOrders { Flight = new FlightOrders { Back = true, BackPressed = true } });
        arena.Update();
        arena.Attack(Player, FighterAction.Chase);
        arena.Update();

        Assert.False(arena.Of<OrderRequested>().Last().IsAccepted);
    }

    [Fact]
    public void A_guarded_or_missed_launch_cannot_be_followed()
    {
        MeleeArena arena = new(60, 150);
        arena.Hold(Rival, new FighterOrders { Guard = true });
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.RunUntil(() => arena.Of<HitGuarded>().Any());

        arena.Attack(Player, FighterAction.Chase);
        arena.Update();

        Assert.False(arena.Of<OrderRequested>().Last().IsAccepted);
    }

    [Fact]
    public void A_chased_fighter_can_only_escape()
    {
        MeleeArena arena = Chase(60, FighterAction.LaunchUp);
        arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.Able || arena.Of<HitLanded>().Count() == 2);
        arena.Update();

        FighterActionSet allowed = arena.View(Rival).Allowed;
        Assert.False(allowed.Contains(FighterAction.Strike));
        Assert.False(allowed.Contains(FighterAction.Forward));
        Assert.False(allowed.Contains(FighterAction.Guard));
    }

    [Fact]
    public void Launches_without_a_chain_do_not_count()
    {
        MeleeArena arena = LaunchUp(60);
        arena.RunUntilFree(Player);
        arena.RunUntilFree(Rival);
        arena.Hold(Player, new FighterOrders { Flight = new FlightOrders { Forward = true } });
        arena.Run(2);
        arena.Hold(Player, FighterOrders.None);

        arena.Attack(Player, FighterAction.LaunchForward);
        arena.RunUntil(() => arena.Of<HitLanded>().Count() == 2);

        Assert.Equal(0, arena[Player].Combo);
        Assert.Empty(arena.Of<ComboChanged>());
    }

    [Fact]
    public void The_counter_stops_at_99()
    {
        MeleeArena arena = Chase(60, FighterAction.RushForward);
        arena.Run(0.2);

        for (int i = 0; i < 120; i++)
            arena.Fighters.Hits.Resolve(new HitRequest(Player, Rival, FighterAction.LaunchUp, Vector3.Zero, 0, IsChained: true));

        Assert.Equal(99, arena[Player].Combo);
    }
}
