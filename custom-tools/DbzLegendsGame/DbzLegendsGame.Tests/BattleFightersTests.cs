using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;
using static DbzLegendsGame.Tests.MeleeArena;

namespace DbzLegendsGame.Tests;

public sealed class BattleFightersTests
{
    public static TheoryData<int> Rates => [.. FlightValues.Rates];

    /// <summary>A launch, a chase and a whole rush, at given times.</summary>
    private static readonly (float Time, int Seat, FighterOrders Orders)[] Chain =
    [
        (0.10f, Player, new() { Attack = FighterAction.LaunchUp }),
        (0.75f, Player, new() { Attack = FighterAction.Chase }),
        (0.85f, Player, new() { Attack = FighterAction.RushForward }),
    ];

    /// <summary>The same start, then a launch out of the rush, an escape, a strike, the aura and a launch.</summary>
    private static readonly (float Time, int Seat, FighterOrders Orders)[] Fight =
    [
        .. Chain,
        (3.02f, Player, new() { Attack = FighterAction.LaunchForward }),
        (3.76f, Rival, new() { Escape = true }),
        (6.00f, Rival, new() { Attack = FighterAction.Strike }),
        (7.00f, Player, new() { Aura = true }),
        (9.02f, Player, new() { Attack = FighterAction.LaunchForward }),
    ];

    private static MeleeArena Play(int rate, (float Time, int Seat, FighterOrders Orders)[] script)
    {
        MeleeArena arena = new(rate, 150);
        int next = 0;
        for (int i = 0; i < 12 * rate; i++)
        {
            for (; next < script.Length && script[next].Time <= arena.Fighters.Time + 0.0001f; next++)
                arena.Give(script[next].Seat, script[next].Orders);
            arena.Update();
        }

        return arena;
    }

    [Fact]
    public void A_fight_has_the_same_events_at_every_rate()
    {
        MeleeArena[] fights = [.. FlightValues.Rates.Select(rate => Play(rate, Fight))];

        string[] first = Names(fights[0]);
        Assert.Contains(fights[0].Of<HitLanded>(), hit => hit.Attack == FighterAction.RushForward);
        Assert.Contains(fights[0].Of<OrderRequested>(), order => order is { Action: FighterAction.Escape, IsAccepted: true });
        foreach (MeleeArena fight in fights)
        {
            Assert.Equal(first, Names(fight));
            foreach (int seat in (int[])[Player, Rival])
            {
                Assert.Equal(fights[0][seat].Ki, fight[seat].Ki, 5f);
                Assert.Equal(fights[0][seat].Combo, fight[seat].Combo);
            }
        }
    }

    [Fact]
    public void A_whole_chain_ends_at_the_same_place_at_every_rate()
    {
        MeleeArena[] chains = [.. FlightValues.Rates.Select(rate => Play(rate, Chain))];

        foreach (MeleeArena chain in chains)
        {
            Assert.Equal(51, chain.Of<HitLanded>().Count());
            Assert.Equal(Names(chains[0]), Names(chain));
            foreach (int seat in (int[])[Player, Rival])
                Assert.InRange(Vector3.Distance(chains[0][seat].Position, chain[seat].Position), 0, 1);
        }
    }

    /// <summary>The events without their time nor their place.</summary>
    private static string[] Names(MeleeArena fight) => [.. fight.Events.Select(item => item switch
    {
        HitLanded hit => $"{hit.Attacker} hits {hit.Target} {hit.Attack} {hit.Reaction} {hit.Combo}",
        AttackStarted attack => $"{attack.Fighter} starts {attack.Attack} {attack.IsChained}",
        AttackEnded attack => $"{attack.Fighter} ends {attack.Attack} {attack.IsChained}",
        ReactionStarted reaction => $"{reaction.Fighter} starts {reaction.Reaction}",
        ReactionEnded reaction => $"{reaction.Fighter} ends {reaction.Reaction}",
        OrderRequested order => $"{order.Fighter} asks {order.Action} {order.IsAccepted}",
        ComboChanged combo => $"{combo.Fighter} combo {combo.Combo}",
        GaugeContributed gauge => $"{gauge.Fighter} gauge {gauge.Amount}",
        _ => item.GetType().Name,
    })];

    [Fact]
    public void Blows_never_lower_the_health()
    {
        MeleeArena arena = Play(60, Fight);
        for (int i = 0; i < 100; i++)
            arena.Fighters.Hits.Resolve(new HitRequest(Player, Rival, FighterAction.Strike, Vector3.Zero, 0));

        Assert.Equal(1600, arena[Rival].Health);
    }

    [Fact]
    public void A_fighter_without_health_is_knocked_out_once_and_stays_down()
    {
        MeleeArena arena = new(60, 60, rivalHeight: 100);

        arena.Fighters.HealthOf(Rival).Drain(2000);
        arena.Fighters.HealthOf(Rival).Drain(10);
        arena.Attack(Rival, FighterAction.Strike);
        arena.Run(5);

        Assert.Single(arena.Of<FighterKnockedOut>());
        Assert.Equal((0f, 0f), (arena[Rival].Health, arena[Rival].Position.Y));
        Assert.Equal((FighterCondition.Defeated, FighterReaction.KnockedOut), (arena[Rival].Status.Condition, arena[Rival].Reaction));
        Assert.Empty(arena.Of<AttackStarted>());
        Assert.Equal(HitOutcome.Ignored, arena.Fighters.Hits.Resolve(new HitRequest(Player, Rival, FighterAction.Strike, Vector3.Zero, 0)).Outcome);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_suspended_launch_goes_on_from_where_it_was(int rate)
    {
        MeleeArena arena = new(rate, 150);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.RunUntil(() => arena[Rival].Position.Y > 200);
        FighterSnapshot before = arena[Rival];
        float time = arena.Fighters.Time;

        Suspend(arena, true);
        arena.Run(5);
        Assert.Equal((before, time), (arena[Rival], arena.Fighters.Time));
        Suspend(arena, false);
        arena.RunUntilFree(Rival);

        Assert.InRange(arena[Rival].Position.Y, 627, 653);
    }

    private static void Suspend(MeleeArena arena, bool isSuspended)
    {
        arena.Fighters.SetSuspended(Player, isSuspended);
        arena.Fighters.SetSuspended(Rival, isSuspended);
    }

    [Fact]
    public void A_new_source_of_orders_changes_nothing_else()
    {
        MeleeArena arena = new(60, 150);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Run(0.2);
        FighterSnapshot before = arena[Player];

        arena.Fighters.SetOrderSource(Player, IdleOrderSource.Instance);

        Assert.Equal(before, arena[Player]);
        arena.RunUntil(() => arena.Of<HitLanded>().Any());
    }

    [Fact]
    public void A_fighter_that_is_hit_calls_a_teammate_that_launches_the_opponent()
    {
        MeleeArena arena = new(60, 60);
        arena.Add(4, new Vector3(1500, 0, 0), Player);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.HitByLaunch);

        arena.Give(Rival, new FighterOrders { CallAssist = true });
        arena.Update();
        Assert.Equal(Rival, Assert.Single(arena.Of<AssistRequested>()).Fighter);
        Assert.True(arena.Fighters.Assist(4, Player));
        Assert.False(arena.Fighters.Assist(4, Player));
        arena.RunUntil(() => arena.Of<HitLanded>().Any(hit => hit.Attacker == 4));

        Assert.Equal(16000 - 4000, arena[4].Ki);
        Assert.Equal(FighterCondition.HitByLaunch, arena[Player].Status.Condition);
    }

    [Fact]
    public void A_hit_fighter_keeps_its_opponent_for_a_while()
    {
        MeleeArena arena = new(60, 60);
        Assert.True(arena.Fighters.CanChangeTarget(Rival));

        arena.Attack(Player, FighterAction.Strike);
        arena.Update();

        Assert.False(arena.Fighters.CanChangeTarget(Rival));
        Assert.InRange(arena.RunUntil(() => arena.Fighters.CanChangeTarget(Rival)), 2.98f, 3.05f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_shots_leave_when_the_order_ends(int rate)
    {
        FakeVolley volley = new();
        MeleeArena arena = new(rate, 300, volley: volley);
        arena.Hold(Player, new FighterOrders { Shoot = true });
        arena.Run(0.5);
        Assert.Equal(FighterAction.Shoot, arena[Player].Status.Action);
        arena.Hold(Player, FighterOrders.None);
        float length = arena.RunUntilFree(Player);

        ShotsRequested shots = Assert.Single(arena.Of<ShotsRequested>());
        Assert.Equal((0.5f, 5), (MathF.Round(shots.Charge, 3), shots.Shots));
        Assert.InRange(length, 0.5f, 0.51f + 2f / rate);
        Assert.False(volley.IsCancelled);
        Assert.Single(arena.Of<OrderRequested>());
    }

    [Fact]
    public void A_blow_cancels_the_shots()
    {
        FakeVolley volley = new();
        MeleeArena arena = new(60, 60, volley: volley);
        arena.Hold(Player, new FighterOrders { Shoot = true });
        arena.Run(0.2);

        arena.Attack(Rival, FighterAction.Strike);
        arena.Update();

        Assert.True(volley.IsCancelled);
        Assert.Empty(arena.Of<ShotsRequested>());
    }

    [Fact]
    public void A_fighter_can_be_placed_and_refilled_between_two_scenes()
    {
        MeleeArena arena = new(60, 150);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.RunUntil(() => arena[Rival].Position.Y > 200);

        arena.Fighters.Place(Rival, new Vector3(10, 0, 20));
        arena.Fighters.RefillKi(Player);
        arena.Fighters.ResetCombos();
        arena.Update();

        Assert.Equal(new Vector3(10, 0, 20), arena[Rival].Position);
        Assert.Equal((FighterCondition.Able, FighterReaction.None), (arena[Rival].Status.Condition, arena[Rival].Reaction));
        Assert.Equal(16000, arena[Player].Ki);
    }
}
