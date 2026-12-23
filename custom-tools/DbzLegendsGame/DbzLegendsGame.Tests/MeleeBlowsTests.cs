using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;
using static DbzLegendsGame.Tests.MeleeArena;

namespace DbzLegendsGame.Tests;

public sealed class MeleeBlowsTests
{
    public static TheoryData<int> Rates => [.. FlightValues.Rates];

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_strike_in_reach_touches_once_and_costs_its_ki(int rate)
    {
        MeleeArena arena = new(rate, 60);

        arena.Attack(Player, FighterAction.Strike);
        arena.Update();
        float length = 1f / rate + arena.RunUntilFree(Player);

        HitLanded hit = Assert.Single(arena.Of<HitLanded>());
        Assert.Equal((Player, Rival, FighterAction.Strike), (hit.Attacker, hit.Target, hit.Attack));
        Assert.Equal(16000 - 1200, arena[Player].Ki);
        Assert.Equal(666, Assert.Single(arena.Of<GaugeContributed>()).Amount);
        // One more update sees that the attack is over.
        Assert.InRange(length, 0.75f, 0.76f + 2f / rate);
    }

    [Theory]
    [InlineData(69, true)]
    [InlineData(71, false)]
    [InlineData(80, false)]
    public void A_strike_reaches_70_units(float distance, bool isTouched)
    {
        MeleeArena arena = new(60, distance);

        arena.Attack(Player, FighterAction.Strike);
        arena.Run(1);

        Assert.Equal(isTouched, arena.Of<HitLanded>().Any());
        Assert.Equal(16000 - 1200, arena[Player].Ki);
    }

    // Measured from 150 units: an attack lands between 0.40 and 0.50 s for the launch up. The others have their approach and
    // the time before their blow.
    [Theory]
    [CombinatorialRates(FighterAction.LaunchUp, 0.40f, 0.50f)]
    [CombinatorialRates(FighterAction.LaunchDown, 0.45f, 0.55f)]
    [CombinatorialRates(FighterAction.LaunchForward, 0.75f, 1.05f)]
    public void A_launch_joins_its_opponent_and_lands_in_time(int rate, FighterAction launch, float from, float to)
    {
        MeleeArena arena = new(rate, 150);

        arena.Attack(Player, launch);
        float seconds = arena.RunUntil(() => arena.Of<HitLanded>().Any());

        Assert.InRange(seconds, from, to + 1f / rate);
        Assert.Equal(16000 - 1400, arena[Player].Ki);
        MeleeAttack data = MeleeValues.Settings.Of(launch);
        Vector3 place = new(150 - data.StrikeDistance, data.StrikeHeight, 0);
        Assert.InRange(Vector3.Distance(place, arena[Player].Position), 0, 0.1f);
    }

    [Theory]
    [CombinatorialRates(FighterAction.LaunchUp, 1.25f)]
    [CombinatorialRates(FighterAction.LaunchDown, 1.20f)]
    [CombinatorialRates(FighterAction.LaunchForward, 2.01f)]
    public void A_launch_too_far_strikes_the_air(int rate, FighterAction launch, float length)
    {
        MeleeArena arena = new(rate, 500);

        arena.Attack(Player, launch);
        arena.Update();
        float seconds = 1f / rate + arena.RunUntilFree(Player);

        Assert.Empty(arena.Of<HitLanded>());
        Assert.InRange(seconds, length - 0.01f, length + 0.01f + 2f / rate);
        Assert.True(arena[Player].Position.X < 200);
    }

    [Fact]
    public void Another_attack_is_refused_during_an_attack()
    {
        MeleeArena arena = new(60, 150);

        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Update();
        arena.Attack(Player, FighterAction.Strike);
        arena.Update();

        Assert.Equal([true, false], arena.Of<OrderRequested>().Select(order => order.IsAccepted));
        Assert.Equal(FighterAction.LaunchUp, arena[Player].Status.Action);
    }

    [Fact]
    public void A_fighter_without_ki_is_exhausted_after_its_attack()
    {
        MeleeArena arena = new(60, 150);
        arena.Fighters.EnergyOf(Player).SetKi(1000);

        arena.Attack(Player, FighterAction.Strike);
        arena.Update();
        Assert.Equal(FighterCondition.Able, arena[Player].Status.Condition);
        arena.Run(0.9);
        Assert.Equal(FighterCondition.Exhausted, arena[Player].Status.Condition);
        arena.Attack(Player, FighterAction.Strike);
        arena.Update();
        Assert.False(arena.Of<OrderRequested>().Last().IsAccepted);
        arena.RunUntilFree(Player);

        // The attack, then the whole exhaustion.
        Assert.InRange(arena.Fighters.Time, 3.7f, 3.85f);
        Assert.Equal(400, arena[Player].Ki);
    }

    [Fact]
    public void The_aura_pays_for_the_attacks()
    {
        MeleeArena arena = new(60, 60);
        arena.Give(Player, new FighterOrders { Aura = true, Attack = null });
        arena.Update();
        float before = arena[Player].Ki;

        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Update();

        Assert.True(arena[Player].HasAura);
        Assert.InRange(before - arena[Player].Ki, 1, 20);
    }

    [Fact]
    public void An_attack_stops_a_flight()
    {
        MeleeArena arena = new(60, 400);
        arena.Hold(Player, new FighterOrders { Flight = new FlightOrders { Forward = true } });
        arena.Run(0.2);

        arena.Attack(Player, FighterAction.Strike);
        arena.Update();
        float x = arena[Player].Position.X;
        arena.Run(0.3);

        Assert.Equal(x, arena[Player].Position.X, 0.01f);
    }
}

/// <summary>The same values at each of the rates.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
internal sealed class CombinatorialRatesAttribute(params object[] values) : Xunit.Sdk.DataAttribute
{
    public override IEnumerable<object[]> GetData(System.Reflection.MethodInfo testMethod)
        => FlightValues.Rates.Select(rate => (object[])[rate, .. values]);
}
