using System.ComponentModel;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Battle.Hud;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public class BattleHudViewModelTests
{
    /// <summary>A battle in its fight, with its display.</summary>
    private sealed class Screen
    {
        private readonly float[] _health = Enumerable.Repeat(1600f, 6).ToArray();
        private readonly float[] _ki = Enumerable.Repeat(16000f, 6).ToArray();
        private readonly double _step;
        private double _time;

        public Screen(int rate = 60, BattleConfiguration? configuration = null)
        {
            _step = 1.0 / rate;
            Battle = new BattleFlow(configuration ?? BattleValues.Battle(), BattleValues.Rules);
            Hud = new BattleHudViewModel(Battle, BattleValues.Rules, BattleValues.Hud, 16000);
            Battle.Start();
            Step(4.1);
            Assert.Equal(BattlePhase.Fighting, Battle.Phase);
        }

        public BattleFlow Battle { get; }

        public BattleHudViewModel Hud { get; }

        public FighterPanelViewModel Panel(int seat) => Hud.Panels[seat]!;

        public void SetHealth(int seat, float health) => _health[seat] = health;

        public void SetKi(int seat, float ki) => _ki[seat] = ki;

        public void Step(double? seconds = null, params IBattleEvent[] events)
        {
            double step = seconds ?? _step;
            _time += step;
            foreach (IBattleEvent battleEvent in events)
            {
                Battle.Receive(battleEvent);
                Hud.Receive(battleEvent);
            }

            Battle.Update((float)step, (float)_time);
            Hud.Update((float)step, seat => new FighterSnapshot
            {
                Seat = seat, Position = Vector3.Zero, Status = default, Ki = _ki[seat], Health = _health[seat], Target = Battle.Roster.TargetOf(seat),
            });
        }

        public void Send(params IBattleEvent[] events) => Step(null, events);

        public double SecondsUntil(Func<bool> condition)
        {
            double seconds = 0;
            while (!condition())
            {
                Step();
                seconds += _step;
                Assert.True(seconds < 20, "The display does not go on.");
            }

            return seconds;
        }

        public int[] Rows(int first) => Enumerable.Range(first, 3).Select(seat => Panel(seat).Row).ToArray();
    }

    public static TheoryData<int> Rates => new(30, 60, 144);

    [Fact]
    public void The_active_fighter_is_at_the_top_and_the_others_follow_their_seats()
    {
        var screen = new Screen();
        Assert.Equal([0, 1, 2], screen.Rows(0));
        Assert.Equal((true, false, false), (screen.Panel(0).IsActive, screen.Panel(1).IsActive, screen.Panel(2).IsActive));

        screen.Battle.ChangeActive(BattleSide.Team1, -1);
        screen.Step();

        Assert.Equal([1, 2, 0], screen.Rows(0));
        Assert.Equal([0, 1, 2], screen.Rows(3));
        Assert.True(screen.Panel(2).IsActive && !screen.Panel(0).IsActive);
        Assert.Equal("face-13-normal", screen.Panel(2).TargetPortrait);
    }

    [Fact]
    public void A_seat_without_a_fighter_has_no_panel()
        => Assert.Equal([true, false, false, true, true, false], new Screen(configuration: BattleValues.Battle(1, 2)).Hud.Panels.Select(panel => panel is not null));

    [Fact]
    public void A_defeated_fighter_keeps_its_panel_during_the_knock_out()
    {
        var screen = new Screen();
        screen.SetHealth(0, 0);
        screen.Send(new FighterKnockedOut(5, 0));
        screen.Step(3);
        Assert.True(screen.Panel(0).IsShown);
        Assert.Equal([0, 1, 2], screen.Rows(0));

        screen.Step(0.3);

        Assert.False(screen.Panel(0).IsShown);
        Assert.Equal([0, 0, 1], screen.Rows(0));
        Assert.True(screen.Panel(1).IsActive);
    }

    [Fact]
    public void Everything_leaves_during_a_super_attack_and_comes_back()
    {
        var screen = new Screen();
        screen.Send(new ComboChanged(5, 1, 7), new GaugeContributed(5, 1, 30000));

        Assert.Equal(BattlePhase.SuperAttack, screen.Battle.Phase);
        Assert.All(screen.Hud.Panels, panel => Assert.False(panel!.IsShown || panel.ShowsCombo));
        Assert.False(screen.Hud.Gauge.IsShown || screen.Hud.IsRecordShown);

        screen.Send(new SuperAttackFinished(5));
        Assert.All(screen.Hud.Panels, panel => Assert.True(panel!.IsShown));
        Assert.True(screen.Hud.Gauge.IsShown);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_bar_of_the_health_takes_1_95_seconds_after_a_big_blow(int rate)
    {
        var screen = new Screen(rate);
        screen.SetHealth(0, 1200);

        Assert.InRange(screen.SecondsUntil(() => screen.Panel(0).Health <= 0.75f), 1.95 - 0.01, 1.95 + 1.5 / rate);
        screen.Step();
        Assert.Equal(0.75f, screen.Panel(0).Health);
        Assert.Equal(1f, screen.Panel(1).Health);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_bar_goes_fast_then_slowly(int rate)
    {
        var screen = new Screen(rate);
        screen.SetHealth(0, 1180);

        Assert.InRange(screen.SecondsUntil(() => screen.Panel(0).Health <= 1200f / 1600), 1 - 0.01 + 0.002, 1 + 1.5 / rate);
        Assert.InRange(screen.SecondsUntil(() => screen.Panel(0).Health <= 1180f / 1600), 1 - 1.5 / rate, 1 + 1.5 / rate);
    }

    [Fact]
    public void An_empty_bar_and_the_ki_do_not_wait()
    {
        var screen = new Screen();
        screen.SetHealth(0, 600);
        screen.SetKi(0, 4000);
        screen.Step();
        Assert.True(screen.Panel(0).Health > 0.9f);
        Assert.Equal(0.25f, screen.Panel(0).Ki);

        screen.SetHealth(0, 0);
        screen.Step();

        Assert.Equal(0, screen.Panel(0).Health);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_face_stays_0_40_second_after_the_action(int rate)
    {
        var screen = new Screen(rate);
        screen.Send(new ReactionStarted(5, 3, FighterReaction.Stagger), new AttackStarted(5, 0, FighterAction.Strike, false));
        Assert.Equal(("face-11-hurt", "face-01-attacking"), (screen.Panel(3).Portrait, screen.Panel(0).Portrait));
        Assert.Equal("face-11-hurt", screen.Panel(0).TargetPortrait);
        screen.Step(2);
        Assert.Equal("face-11-hurt", screen.Panel(3).Portrait);

        screen.Send(new ReactionEnded(7, 3, FighterReaction.Stagger));

        Assert.InRange(screen.SecondsUntil(() => screen.Panel(3).Portrait == "face-11-normal"), 0.4 - 1.01 / rate, 0.4 + 1.01 / rate);
        Assert.Equal("face-01-attacking", screen.Panel(0).Portrait);
    }

    [Fact]
    public void The_end_of_an_attack_that_a_blow_stopped_leaves_the_hurt_face()
    {
        var screen = new Screen();
        screen.Send(new AttackStarted(5, 0, FighterAction.Strike, false));
        screen.Send(new ReactionStarted(5, 0, FighterReaction.Stagger), new AttackEnded(5, 0, FighterAction.Strike, false));
        screen.Step(3);

        Assert.Equal("face-01-hurt", screen.Panel(0).Portrait);
    }

    [Fact]
    public void A_chain_is_shown_from_two_hits_and_up_to_99()
    {
        var screen = new Screen();
        screen.Send(new ComboChanged(5, 0, 1));
        Assert.False(screen.Panel(0).ShowsCombo);
        screen.Send(new ComboChanged(5, 0, 2));
        Assert.Equal((true, 2), (screen.Panel(0).ShowsCombo, screen.Panel(0).Combo));
        screen.Send(new ComboChanged(5, 0, 120));
        Assert.Equal((99, 99), (screen.Panel(0).Combo, screen.Hud.Record));

        screen.Send(new ComboChanged(5, 0, 0));

        // The number stays while the panel turns.
        Assert.Equal((false, 99), (screen.Panel(0).ShowsCombo, screen.Panel(0).Combo));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_banner_shows_a_new_record(int rate)
    {
        var screen = new Screen(rate);
        screen.Send(new ComboChanged(5, 0, 1));
        Assert.False(screen.Hud.IsRecordShown);
        screen.Send(new ComboChanged(5, 0, 5));
        Assert.Equal((true, 5), (screen.Hud.IsRecordShown, screen.Hud.Record));
        Assert.InRange(screen.SecondsUntil(() => !screen.Hud.IsRecordShown), 3.61 - 1.01 / rate, 3.61 + 1.01 / rate);

        screen.Send(new ComboChanged(9, 3, 5));
        Assert.False(screen.Hud.IsRecordShown);
        screen.Send(new ComboChanged(9, 3, 6));
        Assert.Equal((true, 6), (screen.Hud.IsRecordShown, screen.Hud.Record));
    }

    [Theory]
    [InlineData(BattleController.Player1, BattleController.Ai, 0, true)]
    [InlineData(BattleController.Player1, BattleController.Ai, 3, false)]
    [InlineData(BattleController.Ai, BattleController.Ai, 3, true)]
    public void The_ai_has_no_record_against_a_player(BattleController first, BattleController second, int seat, bool counts)
    {
        var screen = new Screen(configuration: BattleValues.Battle(first: first, second: second));

        screen.Send(new ComboChanged(5, seat, 4));

        Assert.Equal((counts, 4), (screen.Hud.IsRecordShown, screen.Panel(seat).Combo));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_colours_scroll_and_the_one_that_gains_is_faster(int rate)
    {
        var screen = new Screen(rate);
        BattleGaugeViewModel gauge = screen.Hud.Gauge;
        float team1 = gauge.Team1Scroll, team2 = gauge.Team2Scroll;
        for (int i = 0; i < rate; i++)
            screen.Step();
        Assert.Equal(20, gauge.Team1Scroll - team1, 0.1);
        Assert.Equal(20, gauge.Team2Scroll - team2, 0.1);

        // 1.2 seconds of the follower: 0.35 to reach 160, the rest at 160, then as long to come back to 20.
        screen.Send(new GaugeContributed(6, 0, 5623));
        Assert.Equal((5623 + 30000) / 60000f, gauge.Team1Part, 5);
        Assert.False(gauge.IsFull);
        double way = 0;
        float last = gauge.Team1Scroll;
        for (int i = 1; i < 2 * rate; i++)
        {
            screen.Step();
            way += (gauge.Team1Scroll - last + 128) % 128;
            last = gauge.Team1Scroll;
        }

        // At 20 it would be 40 pixels; the speed over it makes 140 x (1.2 - 0.352) more, at both ends of the ramps.
        Assert.InRange(way, 40 + 140 * 1.2 - 2 - 20.0 / rate, 40 + 140 * 1.2 + 2);
        Assert.All(new[] { gauge.Team1Scroll, gauge.Team2Scroll }, scroll => Assert.InRange(scroll, 0, 128));
    }

    [Fact]
    public void Nothing_is_notified_when_nothing_changes()
    {
        var screen = new Screen();
        var changes = new List<string>();
        void Note(object? sender, PropertyChangedEventArgs change) => changes.Add(change.PropertyName!);
        screen.Hud.PropertyChanged += Note;
        foreach (FighterPanelViewModel? panel in screen.Hud.Panels)
            panel!.PropertyChanged += Note;
        screen.Hud.Gauge.PropertyChanged += Note;

        for (int i = 0; i < 60; i++)
            screen.Step();
        Assert.Equal(["Team1Scroll", "Team2Scroll"], changes.Distinct().Order());

        changes.Clear();
        screen.Step(0);
        Assert.Empty(changes);

        screen.SetKi(2, 8000);
        screen.Step(0);
        Assert.Equal(["Ki"], changes);
    }
}
