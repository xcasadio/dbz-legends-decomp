using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class FighterAiTests
{
    private const int Tries = 20_000;

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    /// <summary>A share of <see cref="Tries"/> at four standard deviations.</summary>
    private static void Near(double expectedPercent, int count, int tries = Tries)
    {
        double p = expectedPercent / 100;
        double tolerance = 4 * Math.Sqrt(p * (1 - p) / tries) + 1e-9;
        Assert.InRange((double)count / tries, p - tolerance, p + tolerance);
    }

    // ---- Moments of the decisions ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_free_fighter_acts_after_its_reaction_time(int rate)
    {
        var body = new AiBody(FighterAiValues.Fighter(), rate) { Distance = 300 };

        double seconds = body.Until(intent => intent.IsNew);

        Assert.InRange(seconds, 0.1, 0.1 + 1.01 / rate);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_refused_order_is_given_up_for_two_seconds(int rate)
    {
        var body = new AiBody(FighterAiValues.Fighter(), rate) { Distance = 300, Obeys = false };
        body.Until(intent => intent.IsNew);

        double seconds = body.Until(intent => intent.IsNew);

        Assert.InRange(seconds, 2.1, 2.1 + 3.0 / rate);
    }

    // VS.EXE enters and leaves the state in one step, then waits the reaction time again.
    [Theory]
    [MemberData(nameof(Rates))]
    public void A_fighter_already_in_front_of_its_target_chooses_again_after_its_reaction_time(int rate)
    {
        FighterAiHabits forward = FighterAiValues.Strong with
        {
            Near = FighterAiValues.Strong.Near with
            {
                LaunchForwardPercent = 0, LaunchUpPercent = 0, LaunchDownPercent = 0, StrikePercent = 0, ShotPercent = 0, GuardPercent = 0,
                RushForwardPercent = 0, RushClockwisePercent = 0, RushCounterclockwisePercent = 0, ForwardPercent = 100,
            },
        };
        var body = new AiBody(FighterAiValues.Fighter(habits: forward), rate) { Distance = 25, Obeys = false, CanGoForward = true };
        body.Until(intent => intent is { IsNew: true, Action: FighterAction.Forward });

        // It does not follow a target that leaves before it chose to.
        Assert.Equal(FighterAction.Stay, body.Update().Action);
        double seconds = 1.0 / rate + body.Until(intent => intent.IsNew);

        Assert.InRange(seconds, 0.1, 0.1 + 2.01 / rate);
    }

    // At 60 units: a move of 0.15 s, then every 0.05 s one chance out of two to attack.
    [Fact]
    public void A_moving_fighter_reconsiders_as_often_at_every_rate()
    {
        double[] means = FlightValues.Rates.Select(rate =>
        {
            double total = 0;
            var ai = FighterAiValues.Fighter();
            const int moves = 4000;
            for (int i = 0; i < moves; i++)
            {
                var body = new AiBody(ai, rate, changes: i * 100) { Distance = 60 };
                body.Start(FighterAction.Forward);
                total += body.Until(intent => intent.IsNew && intent.Action != FighterAction.Forward);
            }

            return total / moves;
        }).ToArray();

        Assert.All(means, mean => Assert.InRange(mean, means[1] - 0.015, means[1] + 0.015));
    }

    [Fact]
    public void The_same_seed_gives_the_same_decisions()
    {
        FighterIntent[] Play(int seed)
        {
            var body = new AiBody(FighterAiValues.Fighter(seed: seed), 60) { Distance = 60 };
            return Enumerable.Range(0, 2000).Select(_ => body.Update()).ToArray();
        }

        Assert.Equal(Play(1), Play(1));
        Assert.NotEqual(Play(1), Play(2));
    }

    // Ten minutes, with attacks of half a second.
    [Fact]
    public void The_shares_of_the_actions_do_not_depend_on_the_rate()
    {
        Dictionary<FighterAction, double>[] shares = FlightValues.Rates.Select(rate =>
        {
            var body = new AiBody(FighterAiValues.Fighter(), rate) { Distance = 60 };
            var counts = new Dictionary<FighterAction, double>();
            double attackSeconds = 0;
            for (int i = 0; i < 600 * rate; i++)
            {
                FighterAction before = body.Action;
                body.Update();
                if (body.Action != before && body.Action != FighterAction.Stay)
                    counts[body.Action] = counts.GetValueOrDefault(body.Action) + 1;
                attackSeconds = body.Action is FighterAction.Stay or FighterAction.Forward or FighterAction.Shoot ? 0 : attackSeconds + 1.0 / rate;
                if (attackSeconds < 0.5)
                    continue;
                body.Start(FighterAction.Stay);
                attackSeconds = 0;
            }

            return counts.ToDictionary(pair => pair.Key, pair => pair.Value / 600);
        }).ToArray();

        foreach (FighterAction action in shares.SelectMany(share => share.Keys).Distinct())
        {
            double[] perSecond = shares.Select(share => share.GetValueOrDefault(action)).ToArray();
            // Four standard deviations of a count over ten minutes, and half an update of delay for each decision.
            Assert.All(perSecond, value => Assert.InRange(value, perSecond[2] * 0.94 - 4 * Math.Sqrt(2 * perSecond[2] / 600), perSecond[2] * 1.06 + 4 * Math.Sqrt(2 * perSecond[2] / 600)));
        }
    }

    // ---- Ki ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void With_a_low_ki_the_fighter_goes_back_for_a_second_then_charges_until_it_is_full(int rate)
    {
        var body = new AiBody(FighterAiValues.Fighter(), rate) { Distance = 40, Ki = 3000 };

        body.Until(intent => intent.IsNew);
        Assert.Equal(FighterAction.Back, body.Action);
        // Going away changes the range, but not the plan.
        body.Distance = 200;
        double seconds = body.Until(intent => intent.IsNew);

        Assert.Equal(FighterAction.Charge, body.Action);
        Assert.InRange(seconds, 1.0, 1.01 + 2.0 / rate);
        body.Ki = 15999;
        body.Hold(3);
        Assert.Equal(FighterAction.Charge, body.Action);
        body.Ki = 16000;
        body.Hold(1);
        Assert.NotEqual(FighterAction.Charge, body.Action);
    }

    [Fact]
    public void A_wall_that_stops_the_retreat_gives_a_new_choice()
    {
        var body = new AiBody(FighterAiValues.Fighter(), 60) { Distance = 40, Ki = 3000 };
        body.Until(intent => intent.IsNew);

        body.Distance = 200;
        body.Start(FighterAction.Stay);
        body.Until(intent => intent.IsNew);

        Assert.Equal(FighterAction.Charge, body.Action);
    }

    [Fact]
    public void A_low_ki_puts_the_aura_out_once_per_state()
    {
        int count = 0;
        for (int i = 0; i < Tries; i++)
        {
            var body = new AiBody(FighterAiValues.Fighter(seed: i), 60) { Distance = 300, Ki = 12000, HasAura = true };
            count += body.Update().Aura == false ? 1 : 0;
        }

        Near(95, count);
    }

    // ---- Attacks ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_shot_is_held_for_the_time_of_the_range(int rate)
    {
        var body = new AiBody(FighterAiValues.Fighter(), rate) { Distance = 300 };
        body.Start(FighterAction.Shoot);

        double seconds = body.Until(intent => intent.Action == FighterAction.Stay);

        Assert.InRange(seconds, 0.4, 0.402 + 1.0 / rate);
    }

    [Fact]
    public void After_a_launch_that_hit_the_fighter_chases_as_often_as_its_habit()
    {
        int chases = 0;
        double total = 0;
        for (int i = 0; i < Tries; i++)
        {
            var body = Hitting(FighterAction.LaunchUp, FighterCondition.HitByLaunch, i, comboLength: 9);
            double seconds = body.Until(intent => intent.IsNew, limit: 4);
            if (body.Action != FighterAction.Chase)
                continue;
            chases++;
            total += seconds;
        }

        Near(50, chases);
        // Half an update late on average.
        Assert.InRange(total / chases, 0.555, 0.59);
    }

    [Fact]
    public void A_launch_that_missed_has_no_follow_up()
    {
        var body = new AiBody(FighterAiValues.Fighter(), 60) { Distance = 60 };
        body.Start(FighterAction.LaunchUp);

        body.Hold(5);

        Assert.Equal(FighterAction.LaunchUp, body.Action);
    }

    [Fact]
    public void After_a_strike_that_hit_the_rushes_have_their_chances()
    {
        Dictionary<FighterAction, int> counts = Enumerable.Range(0, Tries).Select(i =>
        {
            var body = Hitting(FighterAction.Strike, FighterCondition.HitByStrike, i);
            body.Hold(0.3);
            return body.Action;
        }).CountBy(action => action).ToDictionary();

        Near(20, counts[FighterAction.RushForward]);
        Near(25, counts[FighterAction.RushClockwise]);
        Near(25, counts[FighterAction.RushCounterclockwise]);
        Near(30, counts[FighterAction.Strike]);
    }

    [Fact]
    public void A_low_ki_ends_a_combo()
    {
        var body = Hitting(FighterAction.RushForward, FighterCondition.HitByRush, 1);
        body.Ki = 3000;

        body.Until(intent => intent.IsNew);

        Assert.Equal(FighterAction.Back, body.Action);
    }

    // ---- Defense ----

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_thrown_fighter_evades_after_its_delay(int rate)
    {
        var sides = new Dictionary<DashSide, int>();
        int evasions = 0;
        for (int i = 0; i < Tries; i++)
        {
            var body = new AiBody(FighterAiValues.Fighter(seed: i), rate) { Distance = 60 };
            body.Suffer(FighterCondition.HitByLaunch);
            double seconds = body.Until(intent => intent.IsNew, limit: 1);
            if (body.LastIntent.Dash is not { } side)
                continue;
            evasions++;
            sides[side] = sides.GetValueOrDefault(side) + 1;
            Assert.InRange(seconds, 0.15, 0.151 + 1.01 / rate);
        }

        Near(40, evasions);
        Assert.Equal([DashSide.Up, DashSide.Left, DashSide.Right], sides.Keys.Order());
        Assert.All(sides.Values, count => Near(100 / 3.0, count, evasions));
    }

    [Fact]
    public void Without_ki_there_is_no_evasion()
    {
        for (int i = 0; i < 200; i++)
        {
            var body = new AiBody(FighterAiValues.Fighter(seed: i), 60) { Distance = 60, Ki = 1900 };
            body.Suffer(FighterCondition.HitByLaunch);
            body.Hold(1);
            Assert.Null(body.LastIntent.Dash);
        }
    }

    // ---- Repetitions ----

    [Theory]
    [InlineData(0, 30, 5.01)]
    [InlineData(1, 40, 5.01)]
    [InlineData(2, 50, 5.01)]
    public void Repeated_strikes_may_make_the_fighter_alert(int difficulty, int percent, double duration)
    {
        int alerts = 0;
        for (int i = 0; i < Tries; i++)
        {
            var body = new AiBody(FighterAiValues.Fighter(difficulty, seed: i), 60) { Distance = 40, Obeys = false };
            for (int strike = 0; strike < 5; strike++)
            {
                Assert.False(body.Ai.IsAlert);
                body.TargetStarts(FighterAction.Strike);
                body.Update();
            }

            body.Suffer(FighterCondition.HitByStrike);
            body.Update();
            if (!body.Ai.IsAlert)
                continue;
            alerts++;
            if (alerts > 1)
                continue;

            // It does not count while the fighter is hit.
            body.Hold(10);
            Assert.True(body.Ai.IsAlert);
            body.Start(FighterAction.Charge);
            body.Hold(10);
            Assert.True(body.Ai.IsAlert);
            body.Start(FighterAction.Stay);
            body.Hold(duration - 0.1);
            Assert.True(body.Ai.IsAlert);
            body.Hold(0.2);
            Assert.False(body.Ai.IsAlert);
        }

        Near(percent, alerts);
    }

    [Fact]
    public void The_moves_between_the_strikes_do_not_hide_the_repetition()
    {
        var memory = new FighterAiMemory(8);
        int changes = 0;
        void See(FighterAction action) => memory.Update(new FighterAiSituation
        {
            Self = default,
            Target = new FighterStatus(action, FighterCondition.Able, ++changes),
            Distance = 0,
            Ki = 0,
        });

        for (int i = 0; i < 5; i++)
        {
            See(FighterAction.Strike);
            See(FighterAction.Forward);
            See(FighterAction.Back);
            See(FighterAction.Chase);
            See(FighterAction.Stay);
        }

        Assert.Equal(5, memory.TargetStrikes.Count);
        for (int i = 0; i < 4; i++)
            See(FighterAction.Guard);
        Assert.Equal(4, memory.TargetStrikes.Count);
    }

    [Fact]
    public void Shots_that_hit_make_a_repetition()
    {
        var body = new AiBody(FighterAiValues.Fighter(difficulty: 2), 60) { Distance = 300 };

        for (int i = 0; i < 5; i++)
        {
            body.Suffer(FighterCondition.HitByShot);
            body.Update();
        }

        Assert.False(body.Ai.IsAlert);
        // From the sixth on, one chance out of two each time.
        for (int i = 0; i < 20; i++)
        {
            body.Suffer(FighterCondition.HitByShot);
            body.Update();
        }

        Assert.True(body.Ai.IsAlert);
    }

    // The chance to notice replaces the 40 % of the habit.
    [Theory]
    [InlineData(4, 40, 0)]
    [InlineData(5, 30, 30)]
    public void Repeated_launches_may_make_the_fighter_alert(int launches, int evadePercent, int alertPercent)
    {
        int evasions = 0, alerts = 0;
        for (int i = 0; i < Tries; i++)
        {
            var body = new AiBody(FighterAiValues.Fighter(seed: i), 60) { Distance = 40, Obeys = false };
            for (int launch = 0; launch < launches; launch++)
            {
                body.TargetStarts(FighterAction.LaunchDown);
                body.Update();
            }

            body.Suffer(FighterCondition.HitByLaunch);
            body.Hold(0.5);
            alerts += body.Ai.IsAlert ? 1 : 0;
            evasions += body.HasAskedForDash ? 1 : 0;
        }

        Near(evadePercent, evasions);
        Near(alertPercent, alerts);
    }

    [Fact]
    public void An_alert_fighter_always_evades()
    {
        for (int i = 0; i < 100; i++)
        {
            AiBody body = Alerted(i);
            body.Suffer(FighterCondition.HitByRush);

            Assert.NotNull(body.Update().Dash);
        }
    }

    // 40 % for the habit; the player adds 25, 35 or 45 with a launch it repeats.
    [Theory]
    [InlineData(0, true, true, 65)]
    [InlineData(1, true, true, 75)]
    [InlineData(2, true, true, 85)]
    [InlineData(2, false, true, 40)]
    [InlineData(2, true, false, 40)]
    public void The_fighter_counters_better_what_a_player_repeats(int difficulty, bool isPlayer, bool isCombo, int percent)
    {
        int counters = 0;
        for (int i = 0; i < Tries; i++)
        {
            FighterAi ai = FighterAiValues.Fighter(difficulty, seed: i);
            var situation = new FighterAiSituation
            {
                Self = default,
                Target = new FighterStatus(FighterAction.LaunchUp, FighterCondition.Able, 1, isCombo),
                IsTargetPlayer = isPlayer,
                Distance = 40,
                Ki = 16000,
            };
            ai.WantsToCounter(situation, attackerKi: 16000);
            counters += ai.WantsToCounter(situation, attackerKi: 16000) ? 1 : 0;
        }

        Near(percent, counters);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void A_tired_attacker_is_only_countered_in_normal(int difficulty, bool isPossible)
    {
        var situation = new FighterAiSituation { Self = default, Target = new FighterStatus(FighterAction.LaunchUp, FighterCondition.Able, 1), Distance = 40, Ki = 16000 };
        FighterAi ai = FighterAiValues.Fighter(difficulty);

        Assert.Equal(isPossible, Enumerable.Range(0, 100).Any(_ => ai.WantsToCounter(situation, attackerKi: 15)));
    }

    // One value gives back the behaviour of the original game.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_active_fighter_counters_only_if_the_settings_say_so(bool counters)
    {
        FighterAi ai = FighterAiValues.Fighter(settings: FighterAiValues.Settings with { ActiveFighterCounters = counters });
        var situation = new FighterAiSituation
        {
            Self = default,
            Target = new FighterStatus(FighterAction.LaunchUp, FighterCondition.Able, 1),
            IsActive = true,
            Distance = 40,
            Ki = 16000,
        };

        Assert.Equal(counters, Enumerable.Range(0, 100).Any(_ => ai.WantsToCounter(situation, 16000)));
        Assert.Equal(counters, ai.AttackAfterChase(situation, FighterAction.LaunchUp) != null);
        Assert.Contains(Enumerable.Range(0, 100), _ => ai.WantsToCounter(situation with { IsActive = false }, 16000));
    }

    [Fact]
    public void A_defeated_target_is_left_alone()
    {
        var body = new AiBody(FighterAiValues.Fighter(), 60) { Distance = 300 };
        body.Start(FighterAction.Forward);

        body.TargetSuffers(FighterCondition.Defeated);
        body.Hold(5);

        Assert.Equal(FighterAction.Stay, body.Action);
    }

    private static AiBody Hitting(FighterAction attack, FighterCondition result, int seed, int comboLength = 1)
    {
        var body = new AiBody(FighterAiValues.Fighter(seed: seed), 60) { Distance = 60, ComboLength = comboLength };
        body.Start(attack);
        body.Update();
        body.CanFollowUp = true;
        body.TargetSuffers(result);
        return body;
    }

    private static AiBody Alerted(int seed)
    {
        var body = new AiBody(FighterAiValues.Fighter(difficulty: 2, seed: seed), 60) { Distance = 300, Obeys = false };
        while (!body.Ai.IsAlert)
        {
            body.Suffer(FighterCondition.HitByShot);
            body.Update();
        }

        return body;
    }
}

/// <summary>A fighter that does at once what it is asked, against a target that only does what the test says.</summary>
internal sealed class AiBody(FighterAi ai, int rate, int changes = 0)
{
    private readonly float _seconds = 1f / rate;
    private FighterStatus _self = new(FighterAction.Stay, FighterCondition.Able, changes), _target;

    public FighterAi Ai => ai;
    public bool Obeys { get; init; } = true;
    public float Distance { get; set; }
    public float Ki { get; set; } = 16000;
    public bool HasAura { get; set; }
    public bool CanGoForward { get; init; }
    public bool CanFollowUp { get; set; }
    public int ComboLength { get; set; }
    public FighterIntent LastIntent { get; private set; }
    public bool HasAskedForDash { get; private set; }
    public FighterAction Action => _self.Action;

    public void Start(FighterAction action) => _self = new(action, FighterCondition.Able, _self.Changes + 1);

    public void Suffer(FighterCondition condition) => _self = new(FighterAction.Stay, condition, _self.Changes + 1);

    public void TargetStarts(FighterAction action) => _target = new(action, FighterCondition.Able, _target.Changes + 1);

    public void TargetSuffers(FighterCondition condition) => _target = new(FighterAction.Stay, condition, _target.Changes + 1);

    public FighterIntent Update()
    {
        LastIntent = ai.Update(new FighterAiSituation
        {
            Self = _self,
            Target = _target,
            Distance = Distance,
            Ki = Ki,
            HasAura = HasAura,
            CanGoForward = CanGoForward,
            CanFollowUp = CanFollowUp,
            ComboLength = ComboLength,
        }, _seconds);
        HasAskedForDash |= LastIntent.Dash != null;
        if (Obeys && LastIntent.Action != _self.Action && _self.Condition == FighterCondition.Able)
            Start(LastIntent.Action);
        return LastIntent;
    }

    public void Hold(double seconds)
    {
        for (int i = (int)Math.Round(seconds * rate); i > 0; i--)
            Update();
    }

    /// <summary>Returns the time it took, or the limit.</summary>
    public double Until(Predicate<FighterIntent> condition, double limit = 30)
    {
        for (int i = 1; i <= limit * rate; i++)
        {
            if (condition(Update()))
                return i * (double)_seconds;
        }

        return limit;
    }
}
