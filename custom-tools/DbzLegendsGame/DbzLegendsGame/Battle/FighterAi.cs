using CasaEngine.Framework.AI.Messaging;
using CasaEngine.Framework.AI.StateMachines;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Drives one fighter in the place of a player: it looks at the fight and says what it wants. It only asks for what a player
/// can ask, and the fight can refuse. The length of the updates only rounds the moments when it decides.
/// </summary>
public sealed class FighterAi
{
    private readonly FighterAiSettings _settings;
    private readonly FighterAiDifficulty _difficulty;
    private readonly FighterAiHabits _habits, _alertHabits;
    private readonly FighterAiRules _rules;
    private readonly FighterAiMemory _memory;
    private readonly FiniteStateMachine<FighterAi> _states;
    private readonly StateBase _idle = new Idle(), _moving = new Moving(), _retreating = new Retreating(), _guarding = new Guarding(),
        _charging = new Charging(), _attacking = new Attacking(), _hit = new Hit(), _passive = new Passive();

    private FighterAiSituation _situation;
    private FighterIntent _intent;
    private int? _changes;
    private float _alertSeconds;
    private bool _isRetreat;
    private bool _isLaunchKnown;

    /// <param name="difficulty">0 for normal, 1 for super, 2 for potara.</param>
    /// <param name="fighter">The number of the fighter, 1 to 38.</param>
    /// <param name="random">The same seed gives the same fighter.</param>
    public FighterAi(FighterAiSettings settings, FighterAiVariants variants, FighterAiProfileTable profiles, int difficulty, int fighter, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(variants);
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(random);
        _settings = settings;
        _habits = variants.Of(profiles.Of(difficulty, fighter));
        _alertHabits = variants.Alert;
        _difficulty = settings.Difficulties[difficulty];
        _rules = new FighterAiRules(settings, random);
        _memory = new FighterAiMemory(settings.MemoryLength);
        _states = new FiniteStateMachine<FighterAi>(this) { CurrentState = _idle };
    }

    /// <summary>The fighter noticed a repetition: it reacts at once, and defends itself better.</summary>
    public bool IsAlert => _alertSeconds > 0;

    private FighterAiHabits Habits => IsAlert ? _alertHabits : _habits;

    /// <summary>What the fighter wants for the next <paramref name="seconds"/>.</summary>
    public FighterIntent Update(in FighterAiSituation situation, float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        _situation = situation;
        _intent = new FighterIntent(_intent.Action);
        _memory.Update(situation);

        FighterStatus self = situation.Self;
        // A fighter that is hit or that charges stays alert.
        if (IsAlert && !IsHit(self.Condition) && !(self.Condition == FighterCondition.Able && self.Action == FighterAction.Charge))
            _alertSeconds -= seconds;

        if (_changes != self.Changes)
        {
            _changes = self.Changes;
            bool isAble = self.Condition == FighterCondition.Able;
            _isRetreat &= isAble && self.Action == FighterAction.Back;
            _intent = new FighterIntent(isAble ? self.Action : FighterAction.Stay);
            _states.Transition(StateOf(self));
        }
        else if (_isRetreat && _states.CurrentState == _moving)
        {
            _states.Transition(_retreating);
        }

        if (situation.Target.Condition == FighterCondition.Defeated)
            return _intent = new FighterIntent(FighterAction.Stay);

        _states.Update(seconds);
        return _intent;
    }

    /// <summary>
    /// Whether the fighter counters a launch, to ask once when the launch reaches it. The fight decides if a counter is
    /// possible.
    /// </summary>
    /// <param name="attackerKi">The ki of the attacker, which is the target.</param>
    public bool WantsToCounter(in FighterAiSituation situation, float attackerKi)
    {
        FighterStatus attacker = situation.Target;
        bool isRepeated = _memory.Recognizes(attacker.Action);
        _isLaunchKnown = isRepeated && attacker.IsCombo && situation.IsTargetPlayer;

        if (situation.IsActive && !_settings.ActiveFighterCounters)
            return false;
        if ((IsAlert || _difficulty.SparesTiredAttacker) && attackerKi < _settings.CounterAttackerKi)
            return false;
        return _rules.Roll(Habits.Defense.CounterPercent + (_isLaunchKnown ? _difficulty.CounterBonus : 0));
    }

    /// <summary>The attack at the end of a chase, or null to stop there.</summary>
    /// <param name="launch">The launch the fighter flew after.</param>
    public FighterAction? AttackAfterChase(in FighterAiSituation situation, FighterAction launch)
    {
        if ((situation.IsActive && !_settings.ActiveFighterCounters) || situation.Target.Condition == FighterCondition.Defeated)
            return null;
        return _rules.FollowUp(Habits.FollowUps, launch);
    }

    private static bool IsHit(FighterCondition condition) => condition
        is FighterCondition.Exhausted or FighterCondition.Dizzy or FighterCondition.HitByStrike or FighterCondition.HitByShot or FighterCondition.HitByLaunch or FighterCondition.HitByRush;

    private StateBase StateOf(in FighterStatus self)
    {
        if (IsHit(self.Condition))
            return _hit;
        if (self.Condition != FighterCondition.Able)
            return _passive;
        return self.Action switch
        {
            FighterAction.Stay => _idle,
            FighterAction.Forward => _moving,
            FighterAction.Back => _isRetreat ? _retreating : _moving,
            FighterAction.Guard => _guarding,
            FighterAction.Charge => _charging,
            FighterAction.Dash or FighterAction.Chase or FighterAction.Escape or FighterAction.CallAssist => _passive,
            _ => _attacking,
        };
    }

    private void Order(FighterAction action, bool? aura = null, DashSide? dash = null)
    {
        _isRetreat = false;
        _intent = new FighterIntent(action, IsNew: true, aura ?? _intent.Aura, dash);
    }

    private void Order(in FighterAiChoice choice)
    {
        Order(choice.Action!.Value, choice.LightsAura ? true : null);
        _isRetreat = choice.IsRetreat;
    }

    /// <summary>With the aura and a low ki, may put the aura out; returns whether it was the moment to choose.</summary>
    private bool WatchAura(FighterAiAuraLimit limit)
    {
        if (!_situation.HasAura || _situation.Ki >= limit.Ki)
            return false;
        if (_rules.Roll(limit.Percent))
            _intent = _intent with { Aura = false };
        return true;
    }

    /// <summary>A repetition may make the fighter alert; returns whether it does.</summary>
    private bool NoticeRepetition(RepetitionMemory memory, int repeats, float alertSeconds)
    {
        if (IsAlert || memory.Count < repeats || !_rules.Roll(_difficulty.AlertPercent))
            return false;
        _alertSeconds = alertSeconds;
        memory.Clear();
        return true;
    }

    private void TryToEvade()
    {
        if (_situation.Ki < _settings.EvadeKi)
            return;
        int percent = Habits.Defense.EvadePercent;
        if (_situation.Self.Condition == FighterCondition.HitByLaunch && _isLaunchKnown)
            percent += _difficulty.EvadeBonus;
        if (!IsAlert && _memory.TargetLaunches.Count >= _settings.LaunchRepeats)
        {
            percent = _difficulty.AlertPercent;
            NoticeRepetition(_memory.TargetLaunches, _settings.LaunchRepeats, _settings.LaunchAlertSeconds);
        }

        if (_rules.Roll(percent))
            Order(FighterAction.Dash, dash: _rules.EvasionSide());
    }

    private abstract class StateBase(string name) : IState<FighterAi>
    {
        public string Name => name;

        /// <summary>The time since the state started, or since it started again to wait.</summary>
        protected float Elapsed { get; set; }

        public virtual void Enter(FighterAi ai) => Elapsed = 0;

        public void Exit(FighterAi ai)
        {
        }

        public virtual void Update(FighterAi ai, float seconds) => Elapsed += seconds;

        public bool HandleMessage(FighterAi ai, Message message) => false;
    }

    /// <summary>Nothing to decide until something else happens.</summary>
    private sealed class Passive() : StateBase(nameof(Passive));

    private sealed class Idle() : StateBase(nameof(Idle))
    {
        private bool _isAuraWatched, _hasChosen;

        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            _isAuraWatched = true;
            _hasChosen = false;
        }

        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (_isAuraWatched && ai.WatchAura(ai.Habits.Aura.Idle))
                _isAuraWatched = false;

            if (_hasChosen)
            {
                // In front of its target, the fighter goes forward and arrives in the same moment (0x80102194, 0x8010206C):
                // that is done, not refused.
                if (ai._intent.Action == FighterAction.Forward && ai._situation.CanGoForward)
                {
                    ai._intent = new FighterIntent(FighterAction.Stay);
                    Enter(ai);
                    return;
                }

                // The choice changed nothing: it was to wait, or the fight refused it.
                if (Elapsed >= ai._settings.HesitationSeconds)
                    Enter(ai);
                return;
            }

            if (Elapsed < ai.Habits.ReactionSeconds)
                return;
            Elapsed = 0;
            FighterAiChoice choice = ai._rules.Act(ai.Habits, ai._situation);
            _hasChosen = choice.Action != null || choice.IsHesitation;
            if (choice.Action != null)
                ai.Order(choice);
        }
    }

    /// <summary>After a while, the fighter often reconsiders what it is doing.</summary>
    private abstract class Reconsidering(string name) : StateBase(name)
    {
        private float _untilDecision;

        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            _untilDecision = 0;
        }

        protected void Reconsider(FighterAi ai, float seconds)
        {
            _untilDecision -= seconds;
            if (_untilDecision > 0)
                return;
            // What is left keeps the mean time between decisions, whatever the length of the updates.
            _untilDecision = Math.Max(_untilDecision + ai._settings.DecisionSeconds, 0);

            FighterAiChoice choice = ai._rules.Act(ai.Habits, ai._situation);
            if (choice.Action != null)
                ai.Order(choice);
            else if (!choice.IsHesitation)
                Elapsed = 0;
        }
    }

    private sealed class Moving() : Reconsidering(nameof(Moving))
    {
        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            ai.WatchAura(ai.Habits.Aura.Moving);
        }

        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (Elapsed >= ai._rules.MoveSeconds(ai.Habits, ai._situation.Distance))
                Reconsider(ai, seconds);
        }
    }

    private sealed class Guarding() : Reconsidering(nameof(Guarding))
    {
        private bool _isAuraWatched;

        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            _isAuraWatched = true;
        }

        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (_isAuraWatched && ai.WatchAura(ai.Habits.Aura.Idle))
                _isAuraWatched = false;
            if (Elapsed >= ai._settings.GuardSeconds)
                Reconsider(ai, seconds);
        }
    }

    /// <summary>Goes back to have the time to charge.</summary>
    private sealed class Retreating() : StateBase(nameof(Retreating))
    {
        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            ai.WatchAura(ai.Habits.Aura.Moving);
        }

        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (Elapsed >= ai._settings.RetreatSeconds)
                ai.Order(FighterAction.Charge);
        }
    }

    private sealed class Charging() : Reconsidering(nameof(Charging))
    {
        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (ai._situation.HasAura)
                ai._intent = ai._intent with { Aura = false };
            if (ai._situation.Ki >= ai._settings.FullKi)
                Reconsider(ai, seconds);
        }
    }

    private sealed class Attacking() : StateBase(nameof(Attacking))
    {
        // When to go on, once the attack hit.
        private float? _followUpTime;
        private bool _isOver;

        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            _followUpTime = null;
            _isOver = false;
            ai.WatchAura(ai.Habits.Aura.Attacking);
        }

        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (_isOver)
                return;

            ref readonly FighterAiSituation situation = ref ai._situation;
            FighterStatus self = situation.Self;
            if (self.Action == FighterAction.Shoot)
            {
                if (Elapsed < ai._rules.ShotSeconds(ai.Habits, situation.Distance))
                    return;
                _isOver = true;
                ai.Order(FighterAction.Stay);
                return;
            }

            bool hasHit = self.IsLaunching ? situation.CanFollowUp && situation.Target.Condition == FighterCondition.HitByLaunch
                : self.IsRushing ? situation.CanFollowUp && situation.Target.Condition == FighterCondition.HitByRush
                : situation.Target.Condition == FighterCondition.HitByStrike;
            if (!hasHit)
                return;
            _followUpTime ??= FollowUpTime(ai, self);
            if (Elapsed < _followUpTime)
                return;

            _isOver = true;
            if (self.Action == FighterAction.Strike)
            {
                if (situation.Distance < ai._settings.MediumDistance && ai._rules.RushAfterStrike(ai.Habits.Near) is { } rush)
                    ai.Order(rush);
            }
            else if (ai._rules.FindKi(ai.Habits, situation) is { } choice)
            {
                ai.Order(choice);
            }
            else if (ai._rules.GoesOn(ai.Habits, situation.ComboLength))
            {
                ai.Order(self.IsLaunching ? FighterAction.Chase : ai._rules.FollowUp(ai.Habits.FollowUps, self.Action));
            }
        }

        /// <summary>From the start of the attack.</summary>
        private float FollowUpTime(FighterAi ai, in FighterStatus self)
        {
            if (self.Action == FighterAction.Strike)
                return Elapsed + ai.Habits.Near.RushDelaySeconds;
            if (self.IsRushing)
                return ai.IsAlert ? ai._settings.AlertRushSeconds : ai._rules.FollowUpTime(Elapsed);
            return Elapsed + (ai.IsAlert ? ai._settings.AlertLaunchSeconds : ai._rules.FollowUpTime(0));
        }
    }

    private sealed class Hit() : StateBase(nameof(Hit))
    {
        private bool _canEvade;

        public override void Enter(FighterAi ai)
        {
            base.Enter(ai);
            ai.WatchAura(ai.Habits.Aura.Hit);
            _canEvade = ai._situation.Self.Condition switch
            {
                FighterCondition.HitByLaunch or FighterCondition.HitByRush => true,
                FighterCondition.HitByStrike => ai.IsAlert,
                _ => false,
            };
            if (_canEvade || ai.IsAlert)
                return;
            ai.NoticeRepetition(ai._memory.ShotsTaken, ai._settings.ShotRepeats, ai._settings.ShotAlertSeconds);
            ai.NoticeRepetition(ai._memory.TargetStrikes, ai._settings.StrikeRepeats, ai._settings.StrikeAlertSeconds);
        }

        public override void Update(FighterAi ai, float seconds)
        {
            base.Update(ai, seconds);
            if (!_canEvade)
                return;
            bool isAtOnce = ai.IsAlert && ai._situation.Self.Condition == FighterCondition.HitByRush;
            if (!isAtOnce && Elapsed < ai.Habits.Defense.EvadeDelaySeconds)
                return;
            _canEvade = false;
            ai.TryToEvade();
        }
    }
}
