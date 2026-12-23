using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class BattleContractsTests
{
    private const float FullHealth = 1600;

    private sealed class Listener : IGameplayEventListener
    {
        public List<IGameplayEvent> Events { get; } = [];

        public void OnGameplayEvent(IGameplayEvent gameplayEvent) => Events.Add(gameplayEvent);
    }

    private static FighterSnapshot Snapshot(int seat, int target) => new()
    {
        Seat = seat,
        Position = new Vector3(100 * seat, 0, 0),
        Status = new FighterStatus(FighterAction.Stay, FighterCondition.Able, 0),
        Ki = 10_000,
        Health = FullHealth,
        Target = target,
    };

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    [InlineData(5, 1)]
    public void The_first_three_seats_are_team_1(int seat, int team) => Assert.Equal(team, BattleSeats.TeamOf(seat));

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void Another_seat_is_refused(int seat) => Assert.Throws<ArgumentOutOfRangeException>(() => BattleSeats.TeamOf(seat));

    [Fact]
    public void The_health_starts_full_and_only_a_drain_lowers_it()
    {
        var health = new FighterHealth(FullHealth);
        Assert.Equal(FullHealth, health.Current);

        health.Drain(600);

        Assert.Equal(1000, health.Current);
        Assert.False(health.IsKnockedOut);
    }

    [Fact]
    public void A_drain_stops_at_zero_and_knocks_out_once()
    {
        var health = new FighterHealth(FullHealth);
        int knockOuts = 0;
        health.KnockedOut += () => knockOuts++;

        health.Drain(1599);
        Assert.Equal(0, knockOuts);
        health.Drain(5000);
        health.Drain(100);

        Assert.Equal(0, health.Current);
        Assert.True(health.IsKnockedOut);
        Assert.Equal(1, knockOuts);
    }

    [Fact]
    public void A_negative_drain_does_not_heal()
    {
        var health = new FighterHealth(FullHealth);
        health.Drain(100);
        Assert.Throws<ArgumentOutOfRangeException>(() => health.Drain(-50));
        Assert.Equal(1500, health.Current);
    }

    [Fact]
    public void The_idle_source_asks_for_nothing_even_under_attack()
    {
        var view = new FighterView
        {
            Self = Snapshot(0, target: 3),
            Opponent = Snapshot(3, target: 0),
            Allowed = FighterActionSet.Of(FighterAction.Strike, FighterAction.Guard),
            Incoming = new IncomingAttack(3, FighterAction.LaunchUp, 0.2f, CanCounter: true),
        };

        FighterOrders orders = IdleOrderSource.Instance.Read(view, 1f / 60);

        Assert.Equal(FighterOrders.None, orders);
        Assert.Null(orders.Attack);
        Assert.False(orders.Guard || orders.Shoot || orders.Escape || orders.CallAssist);
    }

    [Fact]
    public void A_set_holds_the_actions_it_was_given_and_no_other()
    {
        FighterAction[] given = [FighterAction.Stay, FighterAction.Chase, FighterAction.CallAssist];
        FighterActionSet set = FighterActionSet.Of(given);
        Assert.Equal(given, Enum.GetValues<FighterAction>().Where(set.Contains));
        Assert.DoesNotContain(Enum.GetValues<FighterAction>(), default(FighterActionSet).Contains);
    }

    [Fact]
    public void A_fighter_that_is_hit_does_not_attack()
    {
        foreach (FighterAction action in Enum.GetValues<FighterAction>())
        {
            var status = new FighterStatus(action, FighterCondition.HitByLaunch, 1);
            Assert.False(status.IsAttacking || status.IsLaunching || status.IsRushing);
        }
    }

    [Fact]
    public void The_number_of_a_shout_is_read_back_from_the_name_of_its_event()
    {
        Assert.Equal("Voice3", FighterAnimationEvents.Voice(3));
        Assert.Equal(12, FighterAnimationEvents.VoiceNumber(FighterAnimationEvents.Voice(12)));
        Assert.Null(FighterAnimationEvents.VoiceNumber(FighterAnimationEvents.Dust));
        Assert.Null(FighterAnimationEvents.VoiceNumber("Voice"));
        Assert.Null(FighterAnimationEvents.VoiceNumber("Voice-1"));
    }

    [Fact]
    public void The_events_go_through_the_bus_of_the_world_in_order()
    {
        var bus = new GameplayEventBus();
        var listener = new Listener();
        bus.Register(listener);
        IBattleEvent[] events =
        [
            new HitLanded(1.5f, 0, 3, FighterAction.LaunchUp, FighterReaction.LaunchedUp, Vector3.Up, 2),
            new GaugeContributed(1.5f, 0, 2664),
            new FighterKnockedOut(2, 3),
        ];

        foreach (IBattleEvent battleEvent in events)
            bus.Publish(battleEvent);

        Assert.Equal(events, listener.Events);
    }
}
