using CasaEngine.Framework.AI.StateMachines;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>One fighter of a battle: its flight, its ki, its health and what it is doing. It reads the other fighters as they were
/// when the update started, so the order of the fighters does not matter.</summary>
internal sealed class FighterCombat
{
    private readonly BattleFighters _battle;
    private readonly FiniteStateMachine<FighterCombat> _states;

    private (FighterAction Action, FighterCondition Condition) _shown;
    private int _changes;

    // What asked for the last movement: only this one can say that it was blocked.
    private CombatState? _mover;
    private bool _isGuardHeld;
    private float _dizziness;
    private float _targetLockLeft;
    private float _comboLeft;
    private FighterAction? _counter;
    private float _counterLeft;
    private bool _isShotHeld;

    public FighterCombat(BattleFighters battle, int seat, FighterSetup setup)
    {
        _battle = battle;
        Seat = seat;
        Target = setup.Target;
        Body = setup.Body;
        Orders = setup.Orders;
        Stats = setup.Melee;
        Flight = new FighterFlight(battle.FlightSettings, setup.Flight, setup.Facing);
        Volley = setup.Volley;
        Health = new FighterHealth(setup.Health);
        Health.KnockedOut += Fall;
        _states = new FiniteStateMachine<FighterCombat>(this) { CurrentState = new FreeState() };
        Seen = Snapshot();
    }

    public int Seat { get; }
    public int Target { get; set; }
    public IFighterBody Body { get; }
    public IFighterOrderSource Orders { get; set; }
    public FighterMeleeStats Stats { get; }
    public FighterFlight Flight { get; }
    public FighterHealth Health { get; }
    public IKiBlastVolley? Volley { get; }
    public bool IsSuspended { get; set; }
    public int Combo { get; private set; }

    public CombatState State => (CombatState)_states.CurrentState;

    /// <summary>What the fighter was doing before the blows of this update.</summary>
    public CombatState? StateBeforeBlows { get; set; }

    /// <summary>The fighter when the update started.</summary>
    public FighterSnapshot Seen { get; private set; }

    /// <summary>The movement it wants in this update.</summary>
    public FlightMotion Motion { get; set; }

    public BattleMeleeSettings Settings => _battle.Settings;
    public BattleFlightSettings FlightSettings => _battle.FlightSettings;
    public IBattleSpace Space => _battle.Space;
    public float Time => _battle.Time;
    public Random Random => _battle.Random;
    public FighterCombat Opponent => _battle.Fighter(Target);
    public Vector3 Facing => Flight.Facing;
    public float Ki => Flight.Energy.Ki;
    public bool IsChained => State.IsChained;
    public bool HasVolley => Volley is not null;
    public bool CanChangeTarget => _targetLockLeft <= 0;

    /// <summary>The stage stopped the movement that the current action asked for.</summary>
    public bool IsBlocked => _mover == State && Body.IsBlocked;

    /// <summary>The opponent chases this fighter, chains its attacks or counters: this fighter can only escape.</summary>
    public bool IsHeldByOpponent => Opponent.Target == Seat && Opponent.HoldsOpponent;

    private bool HoldsOpponent { get; set; }

    public FighterSnapshot Snapshot() => new()
    {
        Seat = Seat,
        Position = Body.Position,
        Status = new FighterStatus(State.Action, State.Condition, _changes, IsChained),
        Reaction = State.Reaction,
        Ki = Ki,
        HasAura = Flight.Energy.HasAura,
        Health = Health.Current,
        Combo = Combo,
        Target = Target,
    };

    /// <summary>Keeps what the others will read of the fighter during this update.</summary>
    public void Show()
    {
        NoteChange();
        Seen = Snapshot();
        HoldsOpponent = IsChained || State is BlowState { IsCounter: true };
    }

    public FighterView View() => new()
    {
        Self = Seen,
        Opponent = Opponent.Seen,
        Allowed = State.Allowed(this),
        Incoming = Incoming(),
    };

    private IncomingAttack? Incoming()
    {
        IncomingAttack? next = null;
        foreach (FighterCombat other in _battle.All)
        {
            if (other.Target != Seat || other == this || other.State is not BlowState blow || blow.SecondsBeforeHit is not { } seconds)
                continue;
            if (next is null || seconds < next.Value.SecondsBeforeHit)
            {
                bool canCounter = seconds <= Settings.CounterSeconds && CanCounter(this, State, other, blow.Action);
                next = new IncomingAttack(other.Seat, blow.Action, seconds, canCounter);
            }
        }

        return next;
    }

    /// <summary>Whether a fighter that does this can counter an attack, when it asks for it in time.</summary>
    public static bool CanCounter(FighterCombat fighter, CombatState state, FighterCombat attacker, FighterAction attack)
        => attack is FighterAction.LaunchUp or FighterAction.LaunchDown or FighterAction.LaunchForward
           && fighter.Target == attacker.Seat
           && fighter.Ki >= fighter.Settings.ActionKi
           && state.Condition is not (FighterCondition.Dizzy or FighterCondition.Exhausted or FighterCondition.Defeated)
           && state is not EscapeState;

    /// <summary>The fighter asked in time for the counter of this attack.</summary>
    public bool AskedToCounter(FighterAction attack) => _counter == attack && _counterLeft > -CombatState.Rounding;

    public void Order(in FighterOrders orders)
    {
        if (orders.Counter is { } counter)
        {
            _counter = counter;
            _counterLeft = Settings.CounterSeconds;
        }

        State.Order(this, orders);
        // A held order is announced once.
        _isGuardHeld = orders.Guard;
        _isShotHeld = orders.Shoot;
    }

    public void Update(float seconds)
    {
        FightTime(seconds);
        // The flight counts its ki itself.
        bool isFlying = State is FreeState;
        _states.Update(seconds);
        if (!isFlying)
            Flight.Energy.Update(seconds, isCharging: false, isActing: true);
    }

    private void FightTime(float seconds)
    {
        _targetLockLeft -= seconds;
        _counterLeft -= seconds;
        if (IsChained)
        {
            _comboLeft = Settings.Combo.Seconds;
            return;
        }

        _comboLeft -= seconds;
        if (_comboLeft < CombatState.Rounding)
            SetCombo(0);
    }

    /// <summary>Starts what is asked for, if it is allowed now.</summary>
    /// <returns>Whether something started.</returns>
    public bool TryStart(in FighterOrders orders)
    {
        FighterActionSet allowed = State.Allowed(this);
        if (orders.Escape && Accepts(allowed, FighterAction.Escape))
        {
            Spend(Stats.EscapeKi);
            // Like a dash, it lights the aura.
            Flight.Energy.SetAura(true);
            Start(new EscapeState(orders.Flight.Dash ?? DashSide.Up));
            return true;
        }

        if (orders.CallAssist && Accepts(allowed, FighterAction.CallAssist))
            Publish(new AssistRequested(Time, Seat));
        // The flight starts the dash itself.
        if (orders.Flight.Dash is not null && allowed.Contains(FighterAction.Dash) && (Flight.Energy.HasAura || orders.Flight.Power))
        {
            if (State is FreeState)
                return false;
            BecomeFree();
            State.Order(this, orders);
            return true;
        }

        if (orders.Attack is { } attack && Accepts(allowed, attack))
        {
            StartAttack(attack, State is RushState ? BlowState.Start.Chained : BlowState.Start.Free);
            return true;
        }

        if (orders.Shoot && Accepts(allowed, FighterAction.Shoot, isNew: !_isShotHeld) && Volley is { } volley)
        {
            Start(new ShootState(volley));
            return true;
        }

        if (orders.Guard && Accepts(allowed, FighterAction.Guard, isNew: !_isGuardHeld) && State is not GuardState)
        {
            Start(new GuardState());
            return true;
        }

        return false;
    }

    private bool Accepts(FighterActionSet allowed, FighterAction action, bool isNew = true)
    {
        bool isAccepted = allowed.Contains(action);
        if (isNew)
            Publish(new OrderRequested(Time, Seat, action, isAccepted));
        return isAccepted;
    }

    public void StartAttack(FighterAction attack, BlowState.Start start)
    {
        if (RushState.Rushes.Contains(attack))
        {
            Start(new RushState(attack, isChained: start == BlowState.Start.Chained));
            return;
        }

        if (attack == FighterAction.Chase)
        {
            Start(new ChaseState());
            return;
        }

        Spend(start switch
        {
            BlowState.Start.Counter => Stats.CounterKi,
            BlowState.Start.Assist => Stats.AssistKi,
            _ => Stats.Ki.Of(attack),
        });
        Start(new BlowState(attack, start));
    }

    public void BecomeFree() => Start(new FreeState());

    private void Start(CombatState state)
    {
        _states.Transition(state);
        _changes++;
        _shown = (state.Action, state.Condition);
    }

    /// <summary>The flight changes the action without a new state.</summary>
    private void NoteChange()
    {
        if (_shown == (State.Action, State.Condition))
            return;
        _shown = (State.Action, State.Condition);
        _changes++;
    }

    /// <summary>The fighter starts the same action again.</summary>
    public void Restarted() => _changes++;

    /// <summary>The aura pays for the attacks while it burns.</summary>
    public void Spend(float ki)
    {
        if (!Flight.Energy.HasAura)
            Flight.Energy.SetKi(Ki - ki);
    }

    public void Publish(IBattleEvent battleEvent) => _battle.Publish(battleEvent);

    public void FaceOpponent() => Flight.Face(Opponent.Body.Position - Body.Position);

    /// <summary>Asks for a movement that takes the whole update.</summary>
    public void MoveBy(Vector3 step, float seconds)
    {
        float length = step.Length();
        Motion = length > CombatState.Rounding ? new FlightMotion(step / length, length / seconds, null) : FlightMotion.Stop;
        _mover = State;
    }

    /// <summary>Goes to a place at the speed of an attacker that joins its opponent.</summary>
    public void MoveTo(Vector3 place, float seconds)
    {
        Vector3 way = place - Body.Position;
        float length = way.Length(), most = Settings.HomingSpeed * seconds;
        MoveBy(length > most ? way * (most / length) : way, seconds);
    }

    /// <summary>A blow of the fighter touches its opponent.</summary>
    public void Hit(FighterAction attack, Vector3 position)
        => _battle.AddBlow(State, new HitRequest(Seat, Target, attack, position, Time, IsChained));

    /// <summary>Another fighter in the way stops an attack: the fighter staggers.</summary>
    public bool IsStoppedBySomething(Vector3 step)
    {
        if (Space.FighterInWay(Seat, Target, step) is null)
            return false;
        Stagger(FighterCondition.HitByStrike, Vector3.Zero, 0);
        return true;
    }

    /// <summary>The fighter is thrown on another one: both stagger.</summary>
    public void RunInto(int other, Vector3 step) => _battle.AddCrash(Seat, other, step);

    public void Stagger(FighterCondition condition, Vector3 push, float pushSeconds) => React(new StaggerState(condition, push, pushSeconds));

    public void React(ReactionState reaction)
    {
        Motion = FlightMotion.Stop;
        Start(reaction);
    }

    /// <summary>The blow of an opponent landed: the fighter keeps facing it for a while.</summary>
    public void LockTarget() => _targetLockLeft = Settings.TargetLockSeconds;

    public void AddDizziness(float seconds) => _dizziness += seconds;

    public void ClearDizziness() => _dizziness = 0;

    /// <summary>The fighter stays dizzy, gets up, or is free at once in the air.</summary>
    public void EndReaction(bool canBeDizzy)
    {
        if (canBeDizzy && _dizziness > 0)
        {
            float dizziness = _dizziness;
            _dizziness = 0;
            React(new RecoveringState(FighterReaction.Dizzy, dizziness));
            return;
        }

        if (State is LaunchedState && Body.IsOnGround)
        {
            React(new RecoveringState(FighterReaction.GettingUp, Settings.Reactions.GetUpSeconds));
        }
        else
        {
            BecomeFree();
        }
    }

    public void SetCombo(int combo)
    {
        if (combo == Combo)
            return;
        Combo = combo;
        Publish(new ComboChanged(Time, Seat, combo));
    }

    /// <summary>Puts the fighter somewhere, free of what it was doing.</summary>
    public void Place(Vector3 position)
    {
        Body.Teleport(position);
        Motion = FlightMotion.Stop;
        _dizziness = 0;
        if (State is not KnockedOutState)
            BecomeFree();
    }

    private void Fall()
    {
        Flight.Energy.SetAura(false);
        Flight.Energy.SetKi(0);
        Publish(new FighterKnockedOut(Time, Seat));
        React(new KnockedOutState());
    }
}
