using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class FighterAiOrdersTests
{
    private const float Seconds = 1f / 60;

    private static readonly FighterStatus Free = new(FighterAction.Stay, FighterCondition.Able, 0);

    /// <summary>The defense never fails, so that no test depends on a draw.</summary>
    private static readonly FighterAiHabits Sure = FighterAiValues.Strong with
    {
        Defense = new() { EvadeDelaySeconds = 0.1f, EvadePercent = 100, CounterPercent = 100 },
        ComboPercents = [100],
    };

    private static FighterView View(FighterStatus self, FighterStatus opponent, float distance = 60, float ki = 16000, bool aura = false,
        FighterActionSet allowed = default, IncomingAttack? incoming = null) => new()
    {
        Self = new() { Seat = 3, Position = Vector3.Zero, Status = self, Ki = ki, HasAura = aura, Health = 1600, Target = 0 },
        Opponent = new() { Seat = 0, Position = new Vector3(distance, 0, 0), Status = opponent, Ki = 16000, Health = 1600, Target = 3 },
        Allowed = allowed,
        Incoming = incoming,
    };

    private static FighterAiOrders Source(FighterAiHabits? habits = null, FighterAiSettings? settings = null, int seed = FighterAiValues.Seed) =>
        new(FighterAiValues.Fighter(habits: habits ?? Sure, settings: settings, seed: seed));

    private static List<FighterOrders> Read(FighterAiOrders source, FighterView view, double seconds)
    {
        var orders = new List<FighterOrders>();
        for (int i = 0; i < seconds / Seconds; i++)
            orders.Add(source.Read(view, Seconds));
        return orders;
    }

    [Fact]
    public void A_low_ki_makes_it_hold_the_charge_and_put_the_aura_out()
    {
        FighterOrders last = Read(Source(), View(Free, Free, distance: 300, ki: 1000, aura: true), 0.5)[^1];

        Assert.True(last.Flight.Power);
        Assert.False(last.Flight.PowerPressed);
        Assert.False(last.Aura);
    }

    [Fact]
    public void The_real_flight_obeys_the_moves_and_the_charge()
    {
        var charging = new FighterFlight(FlightValues.Settings, FlightValues.First, Vector3.UnitX);
        charging.Energy.SetAura(true);
        FighterOrders charge = Read(Source(), View(Free, Free, distance: 300, ki: 1000, aura: true), 0.5)[^1];
        charging.Energy.SetAura(charge.Aura!.Value);
        charging.Update(charge.Flight, new FlightSituation(Vector3.Zero, new Vector3(300, 0, 0)), Seconds);
        Assert.Equal(FlightState.Charge, charging.State);

        FighterAiFarRange forward = Sure.Far with { ShotPercent = 0, ForwardPercent = 100 };
        var moving = new FighterFlight(FlightValues.Settings, FlightValues.First, Vector3.UnitX);
        FighterOrders move = Read(Source(Sure with { Far = forward }), View(Free, Free, distance: 300), 0.5)[^1];
        moving.Update(move.Flight, new FlightSituation(Vector3.Zero, new Vector3(300, 0, 0)), Seconds);
        Assert.Equal(FlightState.Forward, moving.State);
    }

    [Fact]
    public void An_attack_is_asked_for_once_and_again_when_it_is_refused()
    {
        FighterAiNearRange strike = Sure.Near with { LaunchForwardPercent = 0, LaunchUpPercent = 0, LaunchDownPercent = 0, StrikePercent = 100, ShotPercent = 0 };
        FighterAiOrders source = Source(Sure with { Near = strike });

        List<FighterOrders> first = Read(source, View(Free, Free, distance: 40), 1);
        List<FighterOrders> later = Read(source, View(Free, Free, distance: 40), 1.5);

        Assert.Equal([FighterAction.Strike], first.Where(orders => orders.Attack != null).Select(orders => orders.Attack!.Value));
        Assert.Contains(later, orders => orders.Attack == FighterAction.Strike);
    }

    [Fact]
    public void A_shot_is_held_then_released()
    {
        FighterAiFarRange shot = Sure.Far with { ShotPercent = 100, ForwardPercent = 0 };
        FighterAiOrders source = Source(Sure with { Far = shot });
        Assert.True(Read(source, View(Free, Free, distance: 300), 0.5)[^1].Shoot);

        List<FighterOrders> shooting = Read(source, View(new(FighterAction.Shoot, FighterCondition.Able, 1), Free, distance: 300), 1);

        float held = shooting.TakeWhile(orders => orders.Shoot).Count() * Seconds;
        Assert.Equal(shot.ShotSeconds, held, Seconds * 1.01f);
        Assert.False(shooting[^1].Shoot);
    }

    [Theory]
    [InlineData(FighterCondition.HitByLaunch, true)]
    [InlineData(FighterCondition.HitByRush, true)]
    [InlineData(FighterCondition.HitByShot, false)]
    [InlineData(FighterCondition.Dizzy, false)]
    [InlineData(FighterCondition.GettingUp, false)]
    public void It_escapes_once_from_what_can_be_left(FighterCondition condition, bool escapes)
    {
        List<FighterOrders> orders = Read(Source(), View(new(FighterAction.Stay, condition, 1), Free), 1);

        Assert.Equal(escapes ? 1 : 0, orders.Count(order => order.Escape));
        Assert.All(orders.Where(order => order.Escape), order => Assert.NotNull(order.Flight.Dash));
        Assert.All(orders, order => Assert.Null(order.Attack));
    }

    [Theory]
    [InlineData(FighterAction.Escape)]
    [InlineData(FighterAction.CallAssist)]
    [InlineData(FighterAction.Dash)]
    public void It_asks_for_nothing_during_an_action_that_ends_by_itself(FighterAction action)
    {
        Assert.All(Read(Source(), View(new(action, FighterCondition.Able, 1), Free), 3), order =>
        {
            Assert.Null(order.Attack);
            Assert.False(order.Guard || order.Shoot || order.Escape || order.CallAssist);
        });
    }

    [Theory]
    [InlineData(0, true, 1)]
    [InlineData(1, true, 0)] // Another fighter than the one it faces.
    [InlineData(0, false, 0)]
    public void It_asks_once_to_counter_the_launch_of_its_opponent(int attacker, bool canCounter, int count)
    {
        var incoming = new IncomingAttack(attacker, FighterAction.LaunchDown, 0.2f, canCounter);
        var launching = new FighterStatus(FighterAction.LaunchDown, FighterCondition.Able, 1);

        List<FighterOrders> orders = Read(Source(), View(Free, launching, incoming: incoming), 0.2);

        Assert.Equal(count, orders.Count(order => order.Counter != null));
        Assert.All(orders, order => Assert.True(order.Counter is null or FighterAction.LaunchDown));
    }

    [Fact]
    public void It_draws_the_counter_once_for_each_launch()
    {
        FighterAiHabits hesitant = Sure with { Defense = Sure.Defense with { CounterPercent = 40 } };
        var incoming = new IncomingAttack(0, FighterAction.LaunchUp, 0.2f, true);
        var launching = new FighterStatus(FighterAction.LaunchUp, FighterCondition.Able, 1);

        int counters = Enumerable.Range(0, 2000).Count(seed =>
            Read(Source(hesitant, seed: seed), View(Free, launching, incoming: incoming), 0.2).Exists(order => order.Counter != null));

        Assert.InRange(counters, 700, 900);
    }

    [Fact]
    public void The_teams_say_who_is_active()
    {
        FighterAiSettings asInTheGame = FighterAiValues.Settings with { ActiveFighterCounters = false };
        FighterAiOrders source = Source(settings: asInTheGame);
        source.IsActive = true;
        var incoming = new IncomingAttack(0, FighterAction.LaunchUp, 0.2f, true);

        Assert.Null(source.Read(View(Free, new(FighterAction.LaunchUp, FighterCondition.Able, 1), incoming: incoming), Seconds).Counter);
        source.IsActive = false;
        Assert.NotNull(source.Read(View(Free, new(FighterAction.LaunchUp, FighterCondition.Able, 2), incoming: incoming), Seconds).Counter);
    }

    [Fact]
    public void A_launch_that_hit_is_chased_then_followed_by_one_attack()
    {
        FighterAiOrders source = Source();
        var thrown = new FighterStatus(FighterAction.Stay, FighterCondition.HitByLaunch, 1);
        var launching = new FighterStatus(FighterAction.LaunchUp, FighterCondition.Able, 1);
        var chasing = new FighterStatus(FighterAction.Chase, FighterCondition.Able, 2);

        List<FighterOrders> launch = Read(source, View(launching, thrown, allowed: FighterActionSet.Of(FighterAction.Chase)), 3);
        List<FighterOrders> flight = Read(source, View(chasing, thrown, distance: 400), 0.5);
        FighterActionSet all = FighterActionSet.Of(FighterAction.LaunchUp, FighterAction.LaunchDown, FighterAction.LaunchForward,
            FighterAction.RushForward, FighterAction.RushClockwise, FighterAction.RushCounterclockwise);
        List<FighterOrders> arrival = Read(source, View(chasing, thrown, distance: 90, allowed: all), 0.5);

        Assert.Equal([FighterAction.Chase], launch.Where(order => order.Attack != null).Select(order => order.Attack!.Value));
        Assert.All(flight, order => Assert.Null(order.Attack));
        FighterAction next = Assert.Single(arrival, order => order.Attack != null).Attack!.Value;
        Assert.True(all.Contains(next) && next != FighterAction.LaunchUp);
    }
}
