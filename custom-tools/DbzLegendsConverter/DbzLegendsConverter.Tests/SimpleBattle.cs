using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Tests;
using Microsoft.Xna.Framework;

namespace DbzLegendsConverter.Tests;

// The converter has another FighterView: a drawn side of a fighter.
using FighterView = DbzLegendsGame.Battle.Contracts.FighterView;

/// <summary>
/// A fight between two teams driven by the game, without display: the real flight, and rules of combat just good enough to
/// give the AI every situation. It checks the AI, not the balance: the real fight will replace it (add-fighter-ai, 5.1).
/// </summary>
internal sealed class SimpleBattle
{
    public const float FullHealth = 1600;
    private const float Damage = 50, AttackKi = 1300, ActionKi = 400, BlastKi = 200;
    private const float StrikeReach = 70, LaunchReach = 200, ChaseEnd = 100, CounterSeconds = 0.25f;
    private const float ChaseSpeed = 1994, LaunchDistance = 640, StaggerSeconds = 0.75f, LaunchedSeconds = 0.5f, RushSeconds = 5;

    private static readonly FighterActionSet Launches = FighterActionSet.Of(FighterAction.LaunchUp, FighterAction.LaunchDown, FighterAction.LaunchForward);
    private static readonly FighterActionSet Rushes = FighterActionSet.Of(FighterAction.RushForward, FighterAction.RushClockwise, FighterAction.RushCounterclockwise);
    private static readonly FighterActionSet AfterChase = FighterActionSet.Of(FighterAction.LaunchUp, FighterAction.LaunchDown,
        FighterAction.LaunchForward, FighterAction.RushForward, FighterAction.RushClockwise, FighterAction.RushCounterclockwise);

    private readonly Fighter[] _fighters;
    private readonly float _seconds;

    /// <param name="teams">The fighters by number, the first team then the second, as many in each.</param>
    public SimpleBattle(int[] teams, int rate, Func<int, Random, FighterAi> brain, Func<int, FighterFlightStats> flight, float retaliationSeconds, int seed)
    {
        _seconds = 1f / rate;
        TeamSize = teams.Length / 2;
        var random = new Random(seed);
        _fighters = teams.Select((number, index) =>
        {
            int side = index < TeamSize ? 0 : 1, rank = index % TeamSize;
            var place = new Vector3(side == 0 ? -160 : 160, 0, rank * 100);
            var opponent = new Vector3(-place.X, 0, place.Z);
            return new Fighter
            {
                Side = side,
                Rank = rank,
                Body = new FlyingBody(rate, place, opponent, flight(number)),
                Orders = new FighterAiOrders(brain(number, new Random(random.Next()))) { IsActive = rank == 0 },
                Targeting = new FighterAiTargeting(rank, retaliationSeconds),
                Target = rank,
            };
        }).ToArray();
    }

    public int TeamSize { get; }
    public double Time { get; private set; }
    public bool IsOver => Enumerable.Range(0, 2).Any(side => Team(side).All(fighter => fighter.IsDefeated));

    /// <summary>How many times each action started, and each condition.</summary>
    public Dictionary<FighterAction, int> Actions { get; } = [];
    public Dictionary<FighterCondition, int> Conditions { get; } = [];

    /// <summary>What happened, to compare two fights.</summary>
    public List<(double Time, int Fighter, FighterStatus Status)> History { get; } = [];

    public void Update()
    {
        foreach (Fighter fighter in _fighters)
            ChooseTarget(fighter);
        // Everyone decides from the same moment.
        FighterSnapshot[] all = _fighters.Select(Snapshot).ToArray();
        var orders = new FighterOrders[_fighters.Length];
        for (int i = 0; i < _fighters.Length; i++)
        {
            Fighter fighter = _fighters[i];
            if (fighter.IsDefeated)
                continue;
            int opponent = IndexOf(OpponentOf(fighter));
            var view = new FighterView { Self = all[i], Opponent = all[opponent], Allowed = Allowed(fighter), Incoming = Incoming(fighter) };
            orders[i] = fighter.Orders.Read(view, _seconds);
            Check(orders[i], view);
        }

        for (int i = 0; i < _fighters.Length; i++)
        {
            if (!_fighters[i].IsDefeated)
                Obey(_fighters[i], orders[i]);
        }

        foreach (Fighter fighter in _fighters)
        {
            if (!fighter.IsDefeated)
                Advance(fighter);
        }

        Time += _seconds;
    }

    /// <summary>An order that a fight cannot understand is a defect of the AI.</summary>
    private static void Check(in FighterOrders orders, in FighterView view)
    {
        int count = (orders.Attack != null ? 1 : 0) + (orders.Guard ? 1 : 0) + (orders.Shoot ? 1 : 0) + (orders.Escape ? 1 : 0)
                    + (orders.Flight.Forward ? 1 : 0) + (orders.Flight.Back ? 1 : 0);
        bool isKnown = count <= 1
                       && !orders.CallAssist
                       && (orders.Attack is not { } attack || attack is FighterAction.Strike or FighterAction.Chase || AfterChase.Contains(attack))
                       && (orders.Counter is not { } counter || (view.Incoming is { CanCounter: true } incoming && incoming.Attack == counter))
                       && (!orders.Escape || (view.Self.Status.Condition != FighterCondition.Able && orders.Flight.Dash != null));
        if (!isKnown)
            throw new InvalidOperationException($"Unknown orders {orders} for {view.Self.Status}.");
    }

    private void Obey(Fighter fighter, in FighterOrders orders)
    {
        FighterEnergy energy = fighter.Body.Flight.Energy;
        if (orders.Aura is { } aura)
            energy.SetAura(aura);
        if (orders.Counter is { } counter)
            fighter.Counter = counter;

        if (fighter.Status.Condition is FighterCondition.HitByLaunch or FighterCondition.HitByRush && orders.Escape && energy.Ki >= ActionKi)
        {
            energy.SetKi(energy.Ki - ActionKi);
            Start(fighter, FighterAction.Escape);
            return;
        }

        if (fighter.Status.Condition != FighterCondition.Able)
            return;

        if (fighter.Status.Action == FighterAction.Shoot)
        {
            if (orders.Shoot)
                return;
            if (Distance(fighter) < 512)
                Hit(fighter, OpponentOf(fighter), FighterCondition.HitByShot);
            Start(fighter, FighterAction.Stay);
        }

        if (orders.Attack is { } attack && energy.Ki >= ActionKi && (fighter.IsFree ? !Rushes.Contains(attack) && attack != FighterAction.Chase : Allowed(fighter).Contains(attack)))
        {
            bool isCombo = !fighter.IsFree && fighter.Status.Action != FighterAction.Strike;
            fighter.Combo = isCombo && attack != FighterAction.Chase ? fighter.Combo + 1 : fighter.Combo;
            energy.SetKi(energy.Ki - (attack == FighterAction.Chase ? ActionKi : AttackKi));
            if (Rushes.Contains(attack))
                Hit(fighter, OpponentOf(fighter), FighterCondition.HitByRush);
            Start(fighter, attack, isCombo);
            return;
        }

        if (!fighter.IsFree)
            return;
        fighter.Combo = 0;
        fighter.Flight = orders.Flight with { Dash = null };
        FighterAction action = orders.Shoot ? FighterAction.Shoot : orders.Guard ? FighterAction.Guard : FighterAction.Stay;
        if (orders.Shoot)
            energy.SetKi(energy.Ki - BlastKi);
        if (action != FighterAction.Stay || fighter.Status.Action is FighterAction.Guard)
            Become(fighter, action);
    }

    private void Advance(Fighter fighter)
    {
        Fighter opponent = OpponentOf(fighter);
        fighter.Elapsed += _seconds;
        fighter.Body.Opponent = opponent.Body.Position;
        bool isExhausted = fighter.Body.Flight.Energy.IsExhausted;
        FlightOrders flight = fighter.IsFree && fighter.Status.Action != FighterAction.Guard ? fighter.Flight : default;
        fighter.Flight = default;
        if (fighter.Status.Action != FighterAction.Chase && fighter.Status.Condition != FighterCondition.HitByLaunch)
            fighter.Body.Update(flight);

        if (fighter.Status.Condition != FighterCondition.Able)
        {
            Suffer(fighter, isExhausted);
            return;
        }

        if (fighter.Body.Flight.Energy.IsExhausted)
        {
            Suffers(fighter, FighterCondition.Exhausted);
            return;
        }

        switch (fighter.Status.Action)
        {
            case FighterAction.Strike:
                Blow(fighter, StrikeReach, 0.2f, StaggerSeconds, FighterCondition.HitByStrike);
                break;
            case FighterAction.LaunchUp or FighterAction.LaunchDown or FighterAction.LaunchForward:
                Blow(fighter, LaunchReach, 0.4f, 1.1f, FighterCondition.HitByLaunch);
                break;
            case FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise:
                if (fighter.Elapsed >= RushSeconds || opponent.Status.Condition != FighterCondition.HitByRush)
                    Start(fighter, FighterAction.Stay);
                break;
            case FighterAction.Chase:
                Chase(fighter, opponent);
                break;
            case FighterAction.Escape:
                if (fighter.Elapsed >= 0.25f)
                    Start(fighter, FighterAction.Stay);
                break;
            case FighterAction.Shoot or FighterAction.Guard:
                break;
            default:
                Become(fighter, fighter.Body.Flight.State switch
                {
                    FlightState.Forward => FighterAction.Forward,
                    FlightState.Back => FighterAction.Back,
                    FlightState.Charge => FighterAction.Charge,
                    FlightState.Dash => FighterAction.Dash,
                    _ => FighterAction.Stay,
                });
                break;
        }
    }

    private void Suffer(Fighter fighter, bool isExhausted)
    {
        FighterCondition condition = fighter.Status.Condition;
        if (condition == FighterCondition.HitByLaunch)
        {
            Vector3 thrown = fighter.Body.Position + fighter.Throw * LaunchDistance / LaunchedSeconds * _seconds;
            fighter.Body.Position = Vector3.Clamp(thrown, FlyingBody.ArenaMinimum, FlyingBody.ArenaMaximum);
        }

        bool isOver = condition switch
        {
            FighterCondition.Exhausted => !isExhausted,
            FighterCondition.HitByLaunch => fighter.Elapsed >= LaunchedSeconds && !IsChased(fighter),
            FighterCondition.HitByRush => !_fighters.Any(other => !other.IsDefeated && other.Status.IsRushing && OpponentOf(other) == fighter),
            FighterCondition.GettingUp => fighter.Elapsed >= 0.5f,
            FighterCondition.Dizzy => fighter.Elapsed >= 1,
            _ => fighter.Elapsed >= StaggerSeconds,
        };
        if (!isOver)
            return;
        // The end of a throw depends on where it happens, so that the AI sees both.
        if (condition == FighterCondition.HitByLaunch)
            Suffers(fighter, fighter.Body.Position.Y > 0 ? FighterCondition.Dizzy : FighterCondition.GettingUp);
        else
            Start(fighter, FighterAction.Stay);
    }

    private void Blow(Fighter fighter, float reach, float at, float end, FighterCondition condition)
    {
        if (!fighter.HasBlown && fighter.Elapsed >= at)
        {
            fighter.HasBlown = true;
            if (Distance(fighter) <= reach)
                fighter.HasHit = Hit(fighter, OpponentOf(fighter), condition);
        }

        if (fighter.Status.IsAttacking && fighter.Elapsed >= end && !(fighter.HasHit && OpponentOf(fighter).Status.Condition == condition))
            Start(fighter, FighterAction.Stay);
    }

    private void Chase(Fighter fighter, Fighter opponent)
    {
        if (fighter.HasHit)
        {
            // The AI had one update to ask for what follows.
            Start(fighter, FighterAction.Stay);
            return;
        }

        Vector3 way = opponent.Body.Position - fighter.Body.Position;
        float length = Math.Min(ChaseSpeed * _seconds, Math.Max(way.Length() - ChaseEnd, 0));
        if (length > 0)
            fighter.Body.Position += Vector3.Normalize(way) * length;
        fighter.HasHit = way.Length() - length <= ChaseEnd + 1;
    }

    private bool Hit(Fighter attacker, Fighter target, FighterCondition condition)
    {
        if (target.IsDefeated || target.Status.Condition == FighterCondition.GettingUp || target.Status is { Condition: FighterCondition.Able, Action: FighterAction.Escape })
            return false;
        if (condition == FighterCondition.HitByLaunch && target.Counter == attacker.Status.Action)
        {
            target.Counter = null;
            Suffers(attacker, FighterCondition.HitByStrike);
            return false;
        }

        target.Counter = null;
        if (condition != FighterCondition.HitByRush && target.Status is { Condition: FighterCondition.Able, Action: FighterAction.Guard })
            return false;

        target.Health -= Damage;
        target.Targeting.HitBy(attacker.Rank, target.Rank == ActiveRank(target.Side));
        target.Throw = attacker.Status.Action switch
        {
            FighterAction.LaunchUp => Vector3.Up,
            FighterAction.LaunchDown => Vector3.Down,
            _ => attacker.Body.Flight.Facing,
        };
        Suffers(target, target.Health <= 0 ? FighterCondition.Defeated : condition);
        return true;
    }

    private void ChooseTarget(Fighter fighter)
    {
        if (fighter.IsDefeated)
            return;
        bool[] standing = Team(1 - fighter.Side).Select(opponent => !opponent.IsDefeated).ToArray();
        bool isActive = fighter.Rank == ActiveRank(fighter.Side);
        fighter.Orders.IsActive = isActive;
        if (standing.Contains(true))
            fighter.Target = fighter.Targeting.Update(standing, ActiveRank(1 - fighter.Side), isActive, fighter.IsFree, _seconds);
    }

    /// <summary>The first fighter that stands is the active one.</summary>
    private int ActiveRank(int side) => Math.Max(Array.FindIndex(Team(side).ToArray(), fighter => !fighter.IsDefeated), 0);

    private FighterActionSet Allowed(Fighter fighter)
    {
        FighterStatus status = fighter.Status;
        if (status.Condition != FighterCondition.Able)
            return default;
        FighterCondition opponent = OpponentOf(fighter).Status.Condition;
        if (status.Action == FighterAction.Strike && opponent == FighterCondition.HitByStrike)
            return Rushes;
        if (status.IsLaunching && fighter.HasHit && opponent == FighterCondition.HitByLaunch)
            return FighterActionSet.Of(FighterAction.Chase);
        if (status.IsRushing)
            return Launches;
        return status.Action == FighterAction.Chase && fighter.HasHit ? AfterChase : fighter.IsFree ? Launches : default;
    }

    private IncomingAttack? Incoming(Fighter fighter)
    {
        foreach (Fighter attacker in Team(1 - fighter.Side))
        {
            float before = 0.4f - attacker.Elapsed;
            if (!attacker.IsDefeated && attacker.Status.IsLaunching && !attacker.HasBlown && before is >= 0 and <= CounterSeconds && OpponentOf(attacker) == fighter)
                return new IncomingAttack(IndexOf(attacker), attacker.Status.Action, before, fighter.IsFree && OpponentOf(fighter) == attacker);
        }

        return null;
    }

    private bool IsChased(Fighter fighter) =>
        _fighters.Any(other => !other.IsDefeated && other.Status is { Condition: FighterCondition.Able, Action: FighterAction.Chase } && OpponentOf(other) == fighter);

    private FighterSnapshot Snapshot(Fighter fighter) => new()
    {
        Seat = IndexOf(fighter),
        Position = fighter.Body.Position,
        Status = fighter.Status,
        Ki = fighter.Body.Flight.Energy.Ki,
        HasAura = fighter.Body.Flight.Energy.HasAura,
        Health = Math.Max(fighter.Health, 0),
        Combo = fighter.Combo,
        Target = IndexOf(OpponentOf(fighter)),
    };

    private void Become(Fighter fighter, FighterAction action)
    {
        if (fighter.Status.Action != action)
            Start(fighter, action);
    }

    private void Start(Fighter fighter, FighterAction action, bool isCombo = false) =>
        Set(fighter, new FighterStatus(action, FighterCondition.Able, fighter.Status.Changes + 1, isCombo));

    private void Suffers(Fighter fighter, FighterCondition condition) =>
        Set(fighter, new FighterStatus(FighterAction.Stay, condition, fighter.Status.Changes + 1));

    private void Set(Fighter fighter, FighterStatus status)
    {
        fighter.Status = status;
        fighter.Elapsed = 0;
        fighter.HasHit = fighter.HasBlown = false;
        History.Add((Time, IndexOf(fighter), status));
        if (status.Condition == FighterCondition.Able)
            Actions[status.Action] = Actions.GetValueOrDefault(status.Action) + 1;
        else
            Conditions[status.Condition] = Conditions.GetValueOrDefault(status.Condition) + 1;
    }

    private IEnumerable<Fighter> Team(int side) => _fighters.Skip(side * TeamSize).Take(TeamSize);

    private Fighter OpponentOf(Fighter fighter) => _fighters[(1 - fighter.Side) * TeamSize + fighter.Target];

    private int IndexOf(Fighter fighter) => fighter.Side * TeamSize + fighter.Rank;

    private float Distance(Fighter fighter) => Vector3.Distance(fighter.Body.Position, OpponentOf(fighter).Body.Position);

    private sealed class Fighter
    {
        public required int Side { get; init; }
        public required int Rank { get; init; }
        public required FlyingBody Body { get; init; }
        public required FighterAiOrders Orders { get; init; }
        public required FighterAiTargeting Targeting { get; init; }
        public int Target { get; set; }
        public FighterStatus Status { get; set; }
        public float Health { get; set; } = FullHealth;
        public int Combo { get; set; }

        /// <summary>The time since the status started.</summary>
        public float Elapsed { get; set; }
        public bool HasBlown { get; set; }
        public bool HasHit { get; set; }
        public Vector3 Throw { get; set; }
        public FighterAction? Counter { get; set; }
        public FlightOrders Flight { get; set; }

        public bool IsDefeated => Status.Condition == FighterCondition.Defeated;

        public bool IsFree => Status.Condition == FighterCondition.Able
                              && Status.Action is FighterAction.Stay or FighterAction.Forward or FighterAction.Back or FighterAction.Guard or FighterAction.Charge or FighterAction.Dash;
    }
}
