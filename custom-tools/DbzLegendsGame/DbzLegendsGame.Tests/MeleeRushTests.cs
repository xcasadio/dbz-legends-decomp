using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;
using static DbzLegendsGame.Tests.MeleeArena;

namespace DbzLegendsGame.Tests;

public sealed class MeleeRushTests
{
    public static TheoryData<int> Rates => [.. FlightValues.Rates];

    private static MeleeArena Rush(int rate, FighterAction rush, float height = 0, float ki = 16000)
    {
        MeleeArena arena = new(rate, 60, height, height);
        arena.Attack(Player, FighterAction.Strike);
        arena.Run(0.2);
        arena.Fighters.EnergyOf(Player).SetKi(ki);
        arena.Events.Clear();
        arena.Attack(Player, rush);
        arena.Update();
        Assert.Equal(rush, arena[Player].Status.Action);
        return arena;
    }

    [Theory]
    [CombinatorialRates(FighterAction.RushForward, 3996f)]
    [CombinatorialRates(FighterAction.RushClockwise, 3996f)]
    [CombinatorialRates(FighterAction.RushCounterclockwise, 3996f)]
    public void A_whole_rush_gives_50_blows(int rate, FighterAction rush, float gauge)
    {
        MeleeArena arena = Rush(rate, rush, height: 400);
        Vector3 start = arena[Rival].Position;

        float length = 1f / rate + arena.RunUntilFree(Player);

        Assert.Equal(50, arena.Of<HitLanded>().Count());
        Assert.Equal(gauge, arena.Of<GaugeContributed>().Sum(item => item.Amount), 1f);
        Assert.Equal(16000 - 1400, arena[Player].Ki, 0.5f);
        Assert.InRange(length, 5.61f, 5.63f + 2f / rate);
        Assert.Single(arena.Of<ReactionStarted>());
        Vector3 moved = arena[Rival].Position - start;
        Vector3 expected = rush switch
        {
            FighterAction.RushClockwise => new Vector3(0, 200, 0),
            FighterAction.RushCounterclockwise => new Vector3(0, -200, 0),
            _ => new Vector3(400, 0, 0),
        };
        Assert.InRange(Vector3.Distance(moved, expected), 0, expected.Length() * 0.05f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_turning_rush_stays_on_its_circle(int rate)
    {
        MeleeArena arena = Rush(rate, FighterAction.RushClockwise, height: 100);
        arena.Run(0.2);

        for (int i = 0; i < rate; i++)
        {
            arena.Update();
            Assert.InRange(Vector3.Distance(arena[Player].Position, arena[Rival].Position), 56, 64);
        }
    }

    [Fact]
    public void A_rush_needs_an_opponent_that_staggers()
    {
        MeleeArena arena = new(60, 100);
        arena.Attack(Player, FighterAction.Strike);
        arena.Run(0.2);

        arena.Attack(Player, FighterAction.RushForward);
        arena.Update();

        Assert.False(arena.Of<OrderRequested>().Last().IsAccepted);
        Assert.Equal(FighterAction.Strike, arena[Player].Status.Action);
    }

    [Fact]
    public void A_rush_cannot_be_guarded()
    {
        MeleeArena arena = Rush(60, FighterAction.RushForward);
        arena.Hold(Rival, new FighterOrders { Guard = true });

        arena.Run(1);

        Assert.Empty(arena.Of<HitGuarded>());
        Assert.InRange(arena.Of<HitLanded>().Count(), 10, 11);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_rush_stops_without_ki(int rate)
    {
        MeleeArena arena = Rush(rate, FighterAction.RushForward, ki: 600);

        arena.RunUntil(() => arena[Player].Status.Condition == FighterCondition.Exhausted);

        // 600 to 376, 28 for each blow.
        Assert.Equal(8, arena.Of<HitLanded>().Count());
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void An_escape_ends_a_rush(int rate)
    {
        MeleeArena arena = Rush(rate, FighterAction.RushForward);
        arena.Run(0.5);
        Assert.True(arena.View(Rival).Allowed.Contains(FighterAction.Escape));
        float height = arena[Rival].Position.Y;

        arena.Give(Rival, new FighterOrders { Escape = true });
        arena.Update();
        int blows = arena.Of<HitLanded>().Count();
        // The aura burns from the start of the escape.
        Assert.InRange(arena[Rival].Ki, 16000 - 4000 - 30, 16000 - 4000);
        Assert.Equal(HitOutcome.Ignored, arena.Fighters.Hits.Resolve(new HitRequest(Player, Rival, FighterAction.Strike, Vector3.Zero, 0)).Outcome);
        float length = 1f / rate + arena.RunUntilFree(Rival);

        Assert.Equal(blows, arena.Of<HitLanded>().Count());
        Assert.Equal(FighterAction.Stay, arena[Player].Status.Action);
        Assert.InRange(length, 0.30f, 0.31f + 2f / rate);
        Assert.True(arena[Rival].HasAura);
        Assert.Equal(300, arena[Rival].Position.Y - height, 1f);
    }

    [Fact]
    public void An_escape_needs_ki()
    {
        MeleeArena arena = Rush(60, FighterAction.RushForward);
        arena.Fighters.EnergyOf(Rival).SetKi(399);

        arena.Give(Rival, new FighterOrders { Escape = true });
        arena.Update();

        Assert.False(arena.Of<OrderRequested>().Last().IsAccepted);
        Assert.Equal(FighterCondition.HitByRush, arena[Rival].Status.Condition);
    }

    [Fact]
    public void A_launched_fighter_can_escape_to_a_side()
    {
        MeleeArena arena = new(60, 60);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.HitByLaunch);

        arena.Give(Rival, new FighterOrders { Escape = true, Flight = new FlightOrders { Dash = DashSide.Right } });
        arena.Run(0.4);

        // The rival looks to -X: its right is -Z.
        Assert.Equal(-300, arena[Rival].Position.Z, 1f);
    }
}
