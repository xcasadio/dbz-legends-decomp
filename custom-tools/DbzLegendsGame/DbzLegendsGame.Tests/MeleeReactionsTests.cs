using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;
using static DbzLegendsGame.Tests.MeleeArena;

namespace DbzLegendsGame.Tests;

public sealed class MeleeReactionsTests
{
    public static TheoryData<int> Rates => [.. FlightValues.Rates];

    private static void Launch(MeleeArena arena, FighterAction launch, int attacker = Player)
    {
        arena.Attack(attacker, launch);
        arena.RunUntil(() => arena.Of<HitLanded>().Any());
    }

    private static HitRequest Blast(int shooter, int target, float power = 1) => new(shooter, target, FighterAction.Shoot, Vector3.Zero, 0, Power: power);

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_strike_staggers_and_pushes(int rate)
    {
        MeleeArena arena = new(rate, 60);

        arena.Attack(Player, FighterAction.Strike);
        arena.Update();
        Assert.Equal(FighterCondition.HitByStrike, arena[Rival].Status.Condition);
        float length = arena.RunUntilFree(Rival);

        Assert.InRange(length, 0.75f, 0.76f + 2f / rate);
        Assert.Equal(76, arena[Rival].Position.X, 0.1f);
        Assert.Equal([FighterReaction.Stagger], arena.Of<ReactionStarted>().Select(reaction => reaction.Reaction));
        Assert.Equal([FighterReaction.Stagger], arena.Of<ReactionEnded>().Select(reaction => reaction.Reaction));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_launch_up_throws_640_units_up(int rate)
    {
        MeleeArena arena = new(rate, 150);

        Launch(arena, FighterAction.LaunchUp);
        float length = arena.RunUntilFree(Rival);

        Assert.InRange(arena[Rival].Position.Y, 640 * 0.98f, 640 * 1.02f);
        Assert.InRange(length, 0.40f, 0.41f + 2f / rate);
        HitLanded hit = Assert.Single(arena.Of<HitLanded>());
        Assert.Equal(FighterReaction.LaunchedUp, hit.Reaction);
        Assert.Equal(2664, Assert.Single(arena.Of<GaugeContributed>()).Amount);
        Assert.True(arena.Events.IndexOf(hit) < arena.Events.FindIndex(item => item is GaugeContributed));
        Assert.True(arena.Events.FindIndex(item => item is GaugeContributed) < arena.Events.FindIndex(item => item is ReactionStarted));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_launch_away_throws_800_units_then_the_fighter_gets_up(int rate)
    {
        MeleeArena arena = new(rate, 150);

        Launch(arena, FighterAction.LaunchForward);
        float thrown = arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.GettingUp);
        float gettingUp = arena.RunUntilFree(Rival);

        Assert.InRange(arena[Rival].Position.X - 150, 800 * 0.98f, 800 * 1.02f);
        Assert.InRange(thrown, 0.50f, 0.51f + 2f / rate);
        Assert.InRange(gettingUp, 0.50f, 0.51f + 2f / rate);
    }

    // Measured: 6 whole steps of fall and a part from 700 units, 3 and a part from 200. Then two bounces, and the ground.
    [Theory]
    [CombinatorialRates(700f, 6)]
    [CombinatorialRates(200f, 3)]
    public void A_launch_down_falls_to_the_ground_from_any_height(int rate, float height, int steps)
    {
        MeleeArena arena = new(rate, 60, height, height);

        Launch(arena, FighterAction.LaunchDown);
        float fall = arena.RunUntil(() => arena[Rival].Position.Y <= 0);
        Assert.InRange(fall, MeleeValues.Steps(steps), MeleeValues.Steps(steps + 1) + 1f / rate);

        float top = 0;
        float down = arena.RunUntil(() =>
        {
            top = Math.Max(top, arena[Rival].Position.Y);
            return arena[Rival].Status.Condition == FighterCondition.GettingUp;
        });
        // v² / 2g for the first bounce.
        Assert.InRange(top, 34, 38);
        Assert.InRange(down, MeleeValues.Steps(5 + 7 + 41) - 0.01f, MeleeValues.Steps(5 + 7 + 41) + 3f / rate);
        Assert.Equal(0, arena[Rival].Position.Y, 0.6f);
        arena.RunUntilFree(Rival);
        Assert.Equal(FighterReaction.None, arena[Rival].Reaction);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_edge_of_the_arena_only_stops_a_launch(int rate)
    {
        MeleeArena arena = new(rate, 150, hasLimits: true);

        Launch(arena, FighterAction.LaunchForward);
        float thrown = arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.GettingUp);
        float gettingUp = arena.RunUntilFree(Rival);

        Assert.Equal(480, arena[Rival].Position.X, 0.1f);
        Assert.InRange(thrown, 0.50f, 0.51f + 2f / rate);
        Assert.InRange(gettingUp, 0.50f, 0.51f + 2f / rate);
    }

    [Fact]
    public void A_launched_fighter_staggers_with_the_one_it_meets()
    {
        MeleeArena arena = new(60, 150);
        arena.Add(4, new Vector3(500, 0, 0), Player);

        Launch(arena, FighterAction.LaunchForward);
        arena.RunUntil(() => arena[4].Status.Condition == FighterCondition.HitByStrike);

        Assert.Equal(FighterReaction.Stagger, arena[Rival].Reaction);
        Assert.True(arena[Rival].Position.X < 500);
    }

    [Fact]
    public void A_fighter_in_the_way_stops_an_attack()
    {
        MeleeArena arena = new(60, 190);
        arena.Add(4, new Vector3(95, 0, 0), Player);

        arena.Attack(Player, FighterAction.LaunchForward);
        arena.Run(0.4);

        Assert.Equal(FighterReaction.Stagger, arena[Player].Reaction);
        arena.Run(1.5);
        Assert.Empty(arena.Of<HitLanded>());
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_guarded_launch_only_pushes(int rate)
    {
        MeleeArena arena = new(rate, 150);
        arena.Hold(Rival, new FighterOrders { Guard = true });

        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Run(1.3);

        HitGuarded hit = Assert.Single(arena.Of<HitGuarded>());
        Assert.Equal((Player, Rival, FighterAction.LaunchUp), (hit.Attacker, hit.Target, hit.Attack));
        Assert.Empty(arena.Of<HitLanded>());
        Assert.Empty(arena.Of<GaugeContributed>());
        Assert.Empty(arena.Of<ReactionStarted>());
        Assert.Equal(new Vector3(170, 0, 0), arena[Rival].Position, new Near(0.1f));
        Assert.Equal(FighterAction.Guard, arena[Rival].Status.Action);
    }

    [Fact]
    public void A_guard_only_works_against_the_opponent_it_faces()
    {
        MeleeArena arena = new(60, 60);
        arena.Add(1, new Vector3(500, 0, 0), Rival);
        arena.Fighters.SetTarget(Rival, 1);
        arena.Hold(Rival, new FighterOrders { Guard = true });
        arena.Run(0.1);

        arena.Attack(Player, FighterAction.Strike);
        arena.Update();

        Assert.Single(arena.Of<HitLanded>());
    }

    [Fact]
    public void A_released_guard_lets_the_fighter_act()
    {
        MeleeArena arena = new(60, 60);
        arena.Give(Rival, new FighterOrders { Guard = true });
        arena.Update();
        Assert.Equal(FighterAction.Guard, arena[Rival].Status.Action);

        arena.Run(0.05);

        Assert.Equal(FighterAction.Stay, arena[Rival].Status.Action);
        Assert.Single(arena.Of<OrderRequested>());
    }

    [Fact]
    public void Launches_put_the_aura_out_but_strikes_do_not()
    {
        MeleeArena arena = new(60, 60);
        arena.Fighters.EnergyOf(Rival).SetAura(true);
        arena.Attack(Player, FighterAction.Strike);
        arena.Run(1);
        Assert.True(arena[Rival].HasAura);

        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Run(0.6);

        Assert.False(arena[Rival].HasAura);
    }

    [Fact]
    public void A_strike_does_nothing_to_a_fighter_that_gets_up()
    {
        MeleeArena arena = new(60, 150);
        Launch(arena, FighterAction.LaunchDown);
        arena.RunUntil(() => arena[Rival].Status.Condition == FighterCondition.GettingUp);

        HitResult result = arena.Fighters.Hits.Resolve(new HitRequest(Player, Rival, FighterAction.Strike, Vector3.Zero, arena.Fighters.Time));

        Assert.Equal(HitOutcome.Ignored, result.Outcome);
        Assert.Equal(FighterCondition.GettingUp, arena[Rival].Status.Condition);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Two_strikes_at_the_same_time_both_land(int rate)
    {
        MeleeArena arena = new(rate, 60);

        arena.Attack(Player, FighterAction.Strike);
        arena.Attack(Rival, FighterAction.Strike);
        arena.Update();

        Assert.Equal(2, arena.Of<HitLanded>().Count());
        Assert.Equal(FighterReaction.Stagger, arena[Player].Reaction);
        Assert.Equal(FighterReaction.Stagger, arena[Rival].Reaction);
    }

    [Fact]
    public void A_ki_blast_staggers_and_can_be_guarded_next()
    {
        MeleeArena arena = new(60, 300);
        Assert.Equal(KiBlastResponse.Hit, arena.Fighters.Hits.RespondToKiBlast(Player, Rival));

        HitResult result = arena.Fighters.Hits.Resolve(Blast(Player, Rival, 0.5f));
        Assert.Equal((HitOutcome.Landed, FighterReaction.Stagger, 66.6f), (result.Outcome, result.Reaction, result.Contribution));
        Assert.Equal(FighterCondition.HitByShot, arena[Rival].Status.Condition);

        arena.Hold(Rival, new FighterOrders { Guard = true });
        arena.Update();
        Assert.Equal(HitOutcome.Guarded, arena.Fighters.Hits.Resolve(Blast(Player, Rival)).Outcome);
    }

    [Fact]
    public void The_aura_and_a_strike_deflect_the_ki_blasts()
    {
        MeleeArena arena = new(60, 300);
        arena.Fighters.EnergyOf(Rival).SetAura(true);

        Assert.Equal(KiBlastResponse.Deflect, arena.Fighters.Hits.RespondToKiBlast(Player, Rival));
        Assert.Equal(HitOutcome.Ignored, arena.Fighters.Hits.Resolve(Blast(Player, Rival)).Outcome);
        Assert.Empty(arena.Events);

        arena.Fighters.EnergyOf(Rival).SetAura(false);
        arena.Attack(Rival, FighterAction.Strike);
        arena.Update();
        Assert.Equal(KiBlastResponse.Deflect, arena.Fighters.Hits.RespondToKiBlast(Player, Rival));
    }

    [Fact]
    public void A_ki_blast_goes_through_teammates_and_the_shooter()
    {
        MeleeArena arena = new(60, 300);
        arena.Add(1, new Vector3(0, 0, 200), Rival);

        Assert.Equal(KiBlastResponse.PassThrough, arena.Fighters.Hits.RespondToKiBlast(Player, 1));
        Assert.Equal(KiBlastResponse.PassThrough, arena.Fighters.Hits.RespondToKiBlast(Player, Player));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_view_announces_the_attack_that_comes(int rate)
    {
        MeleeArena arena = new(rate, 150);
        arena.Attack(Player, FighterAction.LaunchUp);
        arena.Update();
        List<float> left = [];

        while (!arena.Of<HitLanded>().Any())
        {
            arena.Update();
            IncomingAttack incoming = Assert.NotNull(arena.View(Rival).Incoming);
            Assert.Equal((Player, FighterAction.LaunchUp), (incoming.Attacker, incoming.Attack));
            left.Add(incoming.SecondsBeforeHit);
        }

        Assert.Equal(left.OrderDescending(), left);
        Assert.InRange(left[^1], 0, 1f / rate + 0.001f);
        arena.Update();
        Assert.Null(arena.View(Rival).Incoming);
    }
}

internal sealed class Near(float tolerance) : IEqualityComparer<Vector3>
{
    public bool Equals(Vector3 a, Vector3 b) => Vector3.Distance(a, b) <= tolerance;

    public int GetHashCode(Vector3 vector) => 0;
}
