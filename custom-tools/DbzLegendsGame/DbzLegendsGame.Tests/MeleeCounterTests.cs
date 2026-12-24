using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;
using static DbzLegendsGame.Tests.MeleeArena;

namespace DbzLegendsGame.Tests;

public sealed class MeleeCounterTests
{
    /// <summary>The rival asks for a counter this long before the blow.</summary>
    private static MeleeArena Counter(int rate, FighterAction attack, FighterAction counter, float before, float height = 0)
    {
        MeleeArena arena = new(rate, 150, height, height);
        arena.Attack(Player, attack);
        arena.Update();
        arena.RunUntil(() => arena.View(Rival).Incoming is { } incoming && incoming.SecondsBeforeHit <= before);
        arena.Give(Rival, new FighterOrders { Counter = counter });
        arena.RunUntil(() => arena.Of<HitCountered>().Any() || arena.Of<HitLanded>().Any());
        return arena;
    }

    [Theory]
    [CombinatorialRates(FighterAction.LaunchUp, 0f, FighterAction.LaunchForward)]
    [CombinatorialRates(FighterAction.LaunchDown, 0f, FighterAction.LaunchForward)]
    [CombinatorialRates(FighterAction.LaunchForward, 0f, FighterAction.LaunchUp)]
    [CombinatorialRates(FighterAction.LaunchForward, 300f, FighterAction.LaunchDown)]
    public void A_countered_launch_is_answered(int rate, FighterAction attack, float height, FighterAction answer)
    {
        MeleeArena arena = Counter(rate, attack, attack, 0.2f, height);

        Assert.Single(arena.Of<HitCountered>());
        Assert.Empty(arena.Of<HitLanded>());
        Assert.Equal(FighterAction.Stay, arena[Player].Status.Action);
        Assert.Equal(answer, arena[Rival].Status.Action);
        Assert.Equal(16000 - 2400, arena[Rival].Ki);

        // The attacker cannot do anything about it.
        arena.Hold(Player, new FighterOrders { Guard = true });
        arena.RunUntil(() => arena.Of<HitLanded>().Any());
        Assert.Equal((Rival, answer), (arena.Of<HitLanded>().Single().Attacker, arena.Of<HitLanded>().Single().Attack));
        Assert.Equal(2664, arena.Of<GaugeContributed>().Single().Amount);
    }

    // Measured in the game: the launch forward that answers a launch up hits 15 steps after it, even from near.
    [Theory]
    [CombinatorialRates]
    public void An_answer_keeps_the_time_of_its_approach(int rate)
    {
        MeleeArena arena = Counter(rate, FighterAction.LaunchUp, FighterAction.LaunchUp, 0.2f);
        arena.RunUntil(() => arena.Of<HitLanded>().Any());

        Assert.Equal(15 * FlightValues.Step, arena.Of<HitLanded>().Single().Time - arena.Of<HitCountered>().Single().Time, 2.0 / rate);
    }

    [Theory]
    [InlineData(FighterAction.LaunchDown, 0.2f)]
    [InlineData(FighterAction.LaunchUp, 0.35f)]
    public void A_wrong_or_early_counter_fails(FighterAction counter, float before)
    {
        MeleeArena arena = Counter(60, FighterAction.LaunchUp, counter, before);

        Assert.Empty(arena.Of<HitCountered>());
        Assert.Equal(FighterReaction.LaunchedUp, arena[Rival].Reaction);
    }

    [Theory]
    [CombinatorialRates]
    public void The_view_says_when_a_counter_works(int rate)
    {
        MeleeArena arena = new(rate, 150);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Update();

        for (; !arena.Of<HitLanded>().Any(); arena.Update())
        {
            if (arena.View(Rival).Incoming is { } incoming)
                Assert.Equal(incoming.SecondsBeforeHit <= MeleeValues.Settings.CounterSeconds, incoming.CanCounter);
        }
    }

    [Fact]
    public void A_counter_needs_ki_and_a_launch()
    {
        MeleeArena arena = new(60, 60);
        arena.Hold(Rival, new FighterOrders { Counter = FighterAction.Strike });
        arena.Attack(Player, FighterAction.Strike);
        arena.Run(1);
        Assert.Empty(arena.Of<HitCountered>());

        arena.Fighters.EnergyOf(Rival).SetKi(399);
        arena.Hold(Rival, new FighterOrders { Counter = FighterAction.LaunchUp });
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Run(1);
        Assert.Empty(arena.Of<HitCountered>());
        Assert.Equal(2, arena.Of<HitLanded>().Count());
    }
}
