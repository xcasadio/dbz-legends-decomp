using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public class BattleFlowTests
{
    /// <summary>Plays a battle at a rate, with events at given moments. The clock of the fighters stops while they are
    /// suspended, as the real one.</summary>
    private sealed class Player
    {
        private readonly double _step;
        private double _fighters;

        public Player(int rate, BattleConfiguration? configuration = null, bool starts = true)
        {
            _step = 1.0 / rate;
            Battle = new BattleFlow(configuration ?? BattleValues.Battle(), BattleValues.Rules);
            Battle.SuperAttackStarted += Requests.Add;
            if (!starts)
                return;
            Assert.True(Battle.Start());
            while (Battle.Phase == BattlePhase.Entering)
                Step();
        }

        public BattleFlow Battle { get; }

        public List<SuperAttackRequested> Requests { get; } = [];

        public double Time { get; private set; }

        public void Step(params Func<float, IBattleEvent>[] events) => Step(_step, events);

        public void Step(double seconds, params Func<float, IBattleEvent>[] events)
        {
            if (!Battle.AreFightersSuspended)
                _fighters += seconds;
            Time += seconds;
            foreach (Func<float, IBattleEvent> make in events)
                Battle.Receive(make((float)_fighters));
            Battle.Update((float)seconds, (float)_fighters);
        }

        /// <summary>Plays events at their moments, counted from now, whatever the fighters do.</summary>
        public void Play(double seconds, params (double Moment, Func<float, IBattleEvent> Make)[] events)
        {
            double start = Time, end = Time + seconds;
            var left = events.OrderBy(entry => entry.Moment).ToList();
            while (Time < end - 1e-9)
            {
                double next = Time + _step;
                _fighters += _step;
                foreach ((double moment, Func<float, IBattleEvent> make) in left.Where(entry => start + entry.Moment <= next + 1e-9).ToList())
                    Battle.Receive(make((float)(_fighters - (next - start - moment))));
                left.RemoveAll(entry => start + entry.Moment <= next + 1e-9);
                Time = next;
                Battle.Update((float)_step, (float)_fighters);
            }
        }

        public double SecondsUntil(Func<BattleFlow, bool> condition, double limit = 20)
        {
            double start = Time;
            while (!condition(Battle))
            {
                Step();
                Assert.True(Time - start < limit, "The battle does not go on.");
            }

            return Time - start;
        }
    }

    private static Func<float, IBattleEvent> Falls(int seat) => time => new FighterKnockedOut(time, seat);

    private static Func<float, IBattleEvent> Gives(int seat, float amount) => time => new GaugeContributed(time, seat, amount);

    private static readonly Func<float, IBattleEvent> SceneEnds = time => new SuperAttackFinished(time);

    public static TheoryData<int> Rates => new(30, 60, 144);

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_fight_starts_after_the_entrance(int rate)
    {
        var player = new Player(rate, starts: false);
        player.Step(10);
        Assert.Equal(BattlePhase.Opening, player.Battle.Phase);

        Assert.True(player.Battle.Start());
        player.Step(Gives(0, 500));
        Assert.False(player.Battle.Start());
        Assert.False(player.Battle.CanPause);
        Assert.False(player.Battle.ChangeActive(BattleSide.Team1, 1));

        Assert.InRange(player.SecondsUntil(battle => battle.Phase == BattlePhase.Fighting), 4 - 2.01 / rate, 4 + 0.01);
        Assert.Equal(0, player.Battle.Balance.Value);
        Assert.True(player.Battle.CanPause);
        Assert.True(player.Battle.ChangeActive(BattleSide.Team1, 1));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_knock_out_lasts_3_21_seconds(int rate)
    {
        var player = new Player(rate);

        player.Step(Falls(0));

        Assert.Equal(BattlePhase.KnockOut, player.Battle.Phase);
        Assert.True(player.Battle.IsLeaving(0));
        Assert.True(player.Battle.CanPause);
        Assert.False(player.Battle.ChangeActive(BattleSide.Team1, 1));
        Assert.InRange(player.SecondsUntil(battle => battle.AreFightersSuspended), 0.05 - 0.001, 0.05 + 1.01 / rate);
        player.Step(Gives(3, 500));
        double seconds = player.SecondsUntil(battle => battle.Phase == BattlePhase.Fighting);

        Assert.InRange(seconds, 3.21 - 0.05 - 3.01 / rate, 3.21);
        Assert.False(player.Battle.Roster.IsStanding(0));
        Assert.Equal((1, 1), (player.Battle.Roster.ActiveOf(BattleSide.Team1), player.Battle.Roster.TargetOf(3)));
        Assert.Equal(0, player.Battle.Balance.Value);
        Assert.False(player.Battle.AreFightersSuspended);
        Assert.Null(player.Battle.Result);
    }

    [Theory]
    [InlineData(30, 0.03, true)]
    [InlineData(60, 0.03, true)]
    [InlineData(144, 0.03, true)]
    [InlineData(30, 0.08, false)]
    [InlineData(60, 0.08, false)]
    [InlineData(144, 0.08, false)]
    public void Two_fighters_leave_together_when_they_fall_almost_together(int rate, double gap, bool isTogether)
    {
        var player = new Player(rate);

        // The higher seat falls first: the order of the seats does not count.
        player.Play(3.5, (0.1, Falls(3)), (0.1 + gap, Falls(0)));

        Assert.False(player.Battle.Roster.IsStanding(3));
        Assert.Equal(!isTogether, player.Battle.Roster.IsStanding(0));
        Assert.Equal(isTogether ? BattlePhase.Fighting : BattlePhase.KnockOut, player.Battle.Phase);
        player.Play(3.21);
        Assert.Equal((BattlePhase.Fighting, false), (player.Battle.Phase, player.Battle.Roster.IsStanding(0)));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void One_long_update_gives_the_same_as_many(int rate)
    {
        var player = new Player(rate);
        player.Step(Falls(0));

        player.Step(3.3);

        Assert.Equal(BattlePhase.Fighting, player.Battle.Phase);
        Assert.False(player.Battle.Roster.IsStanding(0));
    }

    [Theory]
    [InlineData(0, BattleSide.Team2)]
    [InlineData(3, BattleSide.Team1)]
    public void The_last_knock_out_gives_the_winner(int seat, BattleSide winner)
    {
        BattleConfiguration configuration = BattleValues.Battle(1, 1);
        var player = new Player(60, configuration);

        player.Step(Falls(seat));
        Assert.Null(player.Battle.Result);
        player.SecondsUntil(battle => battle.Phase == BattlePhase.Finished);

        Assert.Equal(new BattleResult(winner, configuration), player.Battle.Result);
        BattleResult? result = player.Battle.Result;
        player.Step(Gives(0, 30000), Falls(3), Falls(0));
        player.Step(5);
        Assert.Same(result, player.Battle.Result);
        Assert.Equal((BattlePhase.Finished, 0f, true, false),
            (player.Battle.Phase, player.Battle.Balance.Value, player.Battle.AreFightersSuspended, player.Battle.CanPause));
    }

    [Theory]
    [InlineData(0, 1200, BattleSide.Team1)]
    [InlineData(3, 1200, BattleSide.Team2)]
    [InlineData(3, 0, BattleSide.Team1)]
    public void The_gauge_chooses_between_two_teams_that_fall_together(int seat, float amount, BattleSide winner)
    {
        var player = new Player(60, BattleValues.Battle(1, 1));

        player.Step(Gives(seat, amount));
        player.Step(Falls(0), Falls(3));
        player.SecondsUntil(battle => battle.Phase == BattlePhase.Finished);

        Assert.Equal(winner, player.Battle.Result!.Winner);
    }

    [Theory]
    [InlineData(1, 0, 4)]
    [InlineData(4, 3, 0)]
    public void A_full_gauge_asks_for_one_super_attack_of_the_active_fighter_on_its_target(int giver, int attacker, int target)
    {
        var player = new Player(60);
        BattleSide side = BattleRoster.SideOf(attacker);
        // The target is not the opponent in front.
        while (player.Battle.Roster.TargetOf(attacker) != target)
            player.Battle.ChangeTarget(side, 1);

        player.Step(Gives(giver, 30000));

        SuperAttackRequested request = Assert.Single(player.Requests);
        Assert.Equal((attacker, target), (request.Attacker, request.Target));
        Assert.True(player.Battle.AreFightersSuspended);
        Assert.False(player.Battle.CanPause);
        Assert.False(player.Battle.ChangeTarget(side, 1));
        player.Step(20);
        player.Step(Gives(0, 100));
        Assert.Equal(BattlePhase.SuperAttack, player.Battle.Phase);

        player.Step(SceneEnds);
        Assert.Equal((BattlePhase.Fighting, 0f), (player.Battle.Phase, player.Battle.Balance.Value));
        player.Step(1);
        Assert.Single(player.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_blow_that_fills_the_gauge_and_knocks_out_does_the_knock_out_first(bool isGaugeFirst)
    {
        var player = new Player(60);

        if (isGaugeFirst)
            player.Step(Gives(0, 30000), Falls(3));
        else
            player.Step(Falls(3), Gives(0, 30000));

        Assert.Equal(BattlePhase.KnockOut, player.Battle.Phase);
        Assert.Empty(player.Requests);
        Assert.InRange(player.SecondsUntil(battle => battle.Phase != BattlePhase.KnockOut), 3.1, 3.22);
        Assert.Equal((0, 4), (Assert.Single(player.Requests).Attacker, player.Requests[0].Target));
    }

    [Fact]
    public void No_super_attack_starts_once_the_battle_is_over()
    {
        var player = new Player(60, BattleValues.Battle(1, 1));

        player.Step(Gives(0, 30000), Falls(3));
        player.Step(10);

        Assert.Equal(BattleSide.Team1, player.Battle.Result!.Winner);
        Assert.Empty(player.Requests);
    }

    [Fact]
    public void A_target_the_scene_defeats_has_its_knock_out_after_it()
    {
        var player = new Player(60);
        player.Step(Gives(0, 30000));

        player.Step(Falls(3), Falls(4));
        Assert.Equal(BattlePhase.SuperAttack, player.Battle.Phase);
        player.Step(SceneEnds);

        Assert.Equal((BattlePhase.KnockOut, 0f), (player.Battle.Phase, player.Battle.Balance.Value));
        Assert.True(player.Battle.IsLeaving(3) && player.Battle.IsLeaving(4));
        Assert.InRange(player.SecondsUntil(battle => battle.Phase == BattlePhase.Fighting), 3.1, 3.22);
        Assert.Equal(5, player.Battle.Roster.ActiveOf(BattleSide.Team2));
    }

    [Fact]
    public void A_scene_that_ends_at_once_is_accepted()
    {
        var player = new Player(60);
        player.Battle.SuperAttackStarted += request => player.Battle.Receive(new SuperAttackFinished(request.Time));

        player.Step(Gives(0, 30000));

        Assert.Equal((BattlePhase.Fighting, 0f), (player.Battle.Phase, player.Battle.Balance.Value));
        Assert.Single(player.Requests);
    }

    [Fact]
    public void An_update_without_time_changes_nothing()
    {
        var player = new Player(60);
        player.Step(Falls(0));
        float seconds = player.Battle.PhaseSeconds;

        for (int i = 0; i < 100; i++)
            player.Step(0);

        Assert.Equal((BattlePhase.KnockOut, seconds), (player.Battle.Phase, player.Battle.PhaseSeconds));
    }

    [Fact]
    public void The_same_battle_has_the_same_end_at_every_rate()
    {
        (double, Func<float, IBattleEvent>)[] events =
        [
            (0.111, Gives(0, 666)), (0.512, Gives(4, 1234)), (0.93, Falls(3)), (0.96, Gives(1, 777)), (0.975, Falls(0)), (1.5, Gives(4, 5000)),
            (4.5, Gives(1, 9000)), (4.61, Gives(5, 100)), (4.7, Gives(1, 9000)), (4.8, Gives(1, 25000)), (6.02, Falls(4)), (6.02, SceneEnds),
            (9.4, Gives(5, 812)), (9.41, Falls(1)), (12.8, Gives(5, 700)), (12.9, Gives(2, 300)), (13.0, Falls(5)), (13.04, Falls(2)),
        ];
        var ends = new List<(BattleSide, string, float)>();
        foreach (int rate in new[] { 30, 60, 144 })
        {
            var player = new Player(rate);
            var actives = new List<(int, int)>();
            var balances = new List<float>();
            double start = player.Time;
            for (int i = 0; i < 17; i++)
            {
                double from = player.Time - start;
                player.Play(1, events.Where(entry => entry.Item1 > from && entry.Item1 <= from + 1).Select(entry => (entry.Item1 - from, entry.Item2)).ToArray());
                actives.Add((player.Battle.Roster.ActiveOf(BattleSide.Team1), player.Battle.Roster.ActiveOf(BattleSide.Team2)));
                balances.Add(player.Battle.Balance.Value);
            }

            Assert.Single(player.Requests);
            ends.Add((player.Battle.Result!.Winner, string.Join(" ", actives.Distinct()), balances.Sum()));
        }

        Assert.Equal("(0, 3) (1, 4) (1, 5) (2, 5)", ends[0].Item2);
        Assert.All(ends, end => Assert.Equal((ends[0].Item1, ends[0].Item2), (end.Item1, end.Item2)));
        Assert.All(ends, end => Assert.InRange(end.Item3, ends[0].Item3 - 1, ends[0].Item3 + 1));
    }
}
