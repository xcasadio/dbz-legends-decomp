using CasaEngine.Framework.AI.Messaging;
using CasaEngine.Framework.AI.StateMachines;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The course of a battle: its phases, the K.-O., the super attacks and the winner. It handles the events in the order of
/// their time and ends each phase at its exact moment, so the length of the updates does not change the result. The pause is
/// not a phase: nobody calls <see cref="Update"/> during it.
/// </summary>
public sealed class BattleFlow
{
    private const double Never = double.PositiveInfinity;

    private readonly BattleRules _rules;
    private readonly FiniteStateMachine<BattleFlow> _phases;
    private readonly PhaseState[] _all;
    private readonly List<IBattleEvent> _events = [];

    // At 0 of health: those that leave with the K.-O. of now, and those whose K.-O. did not start yet.
    private readonly List<int> _leaving = [];
    private readonly List<int> _fallen = [];

    // The time of the battle without the pauses, and what the update of now has: its end, and the clock of the fighters then.
    private double _time, _phaseStart, _updateEnd, _fightersTime;
    private bool _isSuperAttackOver;

    public BattleFlow(BattleConfiguration configuration, BattleRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules;
        Roster = new BattleRoster(configuration);
        Balance = new PowerBalance(rules);
        // In the order of BattlePhase.
        _all = [new Opening(), new Entering(), new Fighting(), new KnockOut(), new SuperAttack(), new Finished()];
        _phases = new FiniteStateMachine<BattleFlow>(this) { CurrentState = _all[(int)BattlePhase.Opening] };
    }

    /// <summary>The scene of a super attack has to start. The battle waits for <see cref="SuperAttackFinished"/>.</summary>
    public event Action<SuperAttackRequested>? SuperAttackStarted;

    public BattleRoster Roster { get; }

    public PowerBalance Balance { get; }

    public BattlePhase Phase => Current.Id;

    /// <summary>The time since the phase started, without the pauses.</summary>
    public float PhaseSeconds => (float)(_time - _phaseStart);

    /// <summary>The fighters must not move. They still act for a moment after a K.-O., so that two blows can meet.</summary>
    public bool AreFightersSuspended => Phase is BattlePhase.SuperAttack or BattlePhase.Finished || (Phase == BattlePhase.KnockOut && !IsKnockOutOpen);

    public bool CanPause => Phase is BattlePhase.Fighting or BattlePhase.KnockOut;

    /// <summary>The end of the battle, null before it.</summary>
    public BattleResult? Result { get; private set; }

    private PhaseState Current => (PhaseState)_phases.CurrentState;

    private bool IsKnockOutOpen => _time - _phaseStart <= _rules.SimultaneousKnockOutSeconds;

    /// <summary>START was pressed.</summary>
    /// <returns>Whether the battle was waiting for it.</returns>
    public bool Start()
    {
        if (Phase != BattlePhase.Opening)
            return false;
        Enter(BattlePhase.Entering);
        return true;
    }

    /// <summary>Whether the fighter disappears with the K.-O. of now.</summary>
    public bool IsLeaving(int seat) => Phase == BattlePhase.KnockOut && _leaving.Contains(seat);

    /// <inheritdoc cref="BattleRoster.ChangeActive"/>
    public bool ChangeActive(BattleSide side, int step) => Phase == BattlePhase.Fighting && Roster.ChangeActive(side, step);

    /// <inheritdoc cref="BattleRoster.ChangeTarget"/>
    public bool ChangeTarget(BattleSide side, int step) => Phase == BattlePhase.Fighting && Roster.ChangeTarget(side, step);

    /// <summary>Keeps an event for the update of now, or for the next one.</summary>
    public void Receive(IBattleEvent battleEvent)
    {
        ArgumentNullException.ThrowIfNull(battleEvent);
        _events.Add(battleEvent);
    }

    /// <summary>Goes on for <paramref name="seconds"/>, after the fighters did.</summary>
    /// <param name="fightersTime">The clock of the fighters at the end of the update (<see cref="IBattleFighters.Time"/>),
    /// which stops while they are suspended: it dates the events.</param>
    public void Update(float seconds, float fightersTime)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        _updateEnd = _time + seconds;
        _fightersTime = fightersTime;
        while (true)
        {
            int next = FirstEvent(out double moment);
            double phaseEnd = Math.Max(Current.End(this), _time);
            // Everything that happens at the end of a phase still belongs to it.
            if (next >= 0 && moment <= phaseEnd)
            {
                IBattleEvent battleEvent = _events[next];
                _events.RemoveAt(next);
                _time = moment;
                Handle(battleEvent);
            }
            else if (phaseEnd <= _updateEnd)
            {
                _time = phaseEnd;
                Enter(Current.Next(this));
            }
            else
            {
                break;
            }
        }

        _time = _updateEnd;
    }

    /// <summary>The first event in the order of the time, and among equals in the order they came.</summary>
    private int FirstEvent(out double moment)
    {
        int first = -1;
        moment = Never;
        for (int i = 0; i < _events.Count; i++)
        {
            double candidate = Math.Clamp(_updateEnd - (_fightersTime - _events[i].Time), _time, _updateEnd);
            if (candidate < moment)
                (first, moment) = (i, candidate);
        }

        return first;
    }

    private void Handle(IBattleEvent battleEvent)
    {
        switch (battleEvent)
        {
            case GaugeContributed contribution when Phase == BattlePhase.Fighting || (Phase == BattlePhase.KnockOut && IsKnockOutOpen):
                BattleSide side = BattleRoster.SideOf(contribution.Fighter);
                Balance.Add(side, contribution.Amount, Roster.StandingCount(side), Roster.StandingCount(BattleRoster.Opposite(side)));
                break;
            case FighterKnockedOut { Fighter: var seat } when Roster.IsStanding(seat) && !_leaving.Contains(seat) && !_fallen.Contains(seat):
                (Phase == BattlePhase.KnockOut && IsKnockOutOpen ? _leaving : _fallen).Add(seat);
                break;
            case SuperAttackFinished when Phase == BattlePhase.SuperAttack:
                _isSuperAttackOver = true;
                break;
        }
    }

    private void Enter(BattlePhase phase)
    {
        _phaseStart = _time;
        _phases.Transition(_all[(int)phase]);
    }

    private abstract class PhaseState(BattlePhase id) : IState<BattleFlow>
    {
        public BattlePhase Id => id;
        public string Name { get; } = id.ToString();

        /// <summary>When the phase ends by itself. A moment in the past means now.</summary>
        public virtual double End(BattleFlow battle) => Never;

        /// <summary>The phase after this one. Called once, at its end.</summary>
        public virtual BattlePhase Next(BattleFlow battle) => id;

        public virtual void Enter(BattleFlow battle)
        {
        }

        public void Exit(BattleFlow battle)
        {
        }

        public void Update(BattleFlow battle, float seconds)
        {
        }

        public bool HandleMessage(BattleFlow battle, Message message) => false;
    }

    private sealed class Opening() : PhaseState(BattlePhase.Opening);

    private sealed class Entering() : PhaseState(BattlePhase.Entering)
    {
        public override double End(BattleFlow battle) => battle._phaseStart + battle._rules.EnteringSeconds;

        public override BattlePhase Next(BattleFlow battle) => BattlePhase.Fighting;
    }

    private sealed class Fighting() : PhaseState(BattlePhase.Fighting)
    {
        public override double End(BattleFlow battle) => battle._fallen.Count > 0 || battle.Balance.Winner is not null ? battle._time : Never;

        // A blow can do both: the K.-O. comes first.
        public override BattlePhase Next(BattleFlow battle) => battle._fallen.Count > 0 ? BattlePhase.KnockOut : BattlePhase.SuperAttack;
    }

    private sealed class KnockOut() : PhaseState(BattlePhase.KnockOut)
    {
        public override void Enter(BattleFlow battle)
        {
            battle._leaving.AddRange(battle._fallen);
            battle._fallen.Clear();
        }

        public override double End(BattleFlow battle) => battle._phaseStart + battle._rules.KnockOutSeconds;

        public override BattlePhase Next(BattleFlow battle)
        {
            battle.Roster.Defeat(battle._leaving);
            battle._leaving.Clear();
            bool isTeam1Out = battle.Roster.StandingCount(BattleSide.Team1) == 0, isTeam2Out = battle.Roster.StandingCount(BattleSide.Team2) == 0;
            if (!isTeam1Out && !isTeam2Out)
                return BattlePhase.Fighting;

            BattleSide winner = isTeam1Out && isTeam2Out ? battle.Balance.Favoured : isTeam1Out ? BattleSide.Team2 : BattleSide.Team1;
            battle.Result = new BattleResult(winner, battle.Roster.Configuration);
            return BattlePhase.Finished;
        }
    }

    private sealed class SuperAttack() : PhaseState(BattlePhase.SuperAttack)
    {
        public override void Enter(BattleFlow battle)
        {
            battle._isSuperAttackOver = false;
            int attacker = battle.Roster.ActiveOf(battle.Balance.Favoured);
            float time = (float)(battle._fightersTime - (battle._updateEnd - battle._time));
            battle.SuperAttackStarted?.Invoke(new SuperAttackRequested(time, attacker, battle.Roster.TargetOf(attacker)));
        }

        public override double End(BattleFlow battle) => battle._isSuperAttackOver ? battle._time : Never;

        public override BattlePhase Next(BattleFlow battle)
        {
            battle.Balance.Reset();
            return BattlePhase.Fighting;
        }
    }

    private sealed class Finished() : PhaseState(BattlePhase.Finished);
}
