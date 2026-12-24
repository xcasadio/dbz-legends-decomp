using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>
/// Plays a battle: it gives each fighter its orders and its target, stops the fighters when the phase says so, and applies the
/// super attacks. It shows nothing and reads no gamepad.
/// </summary>
public sealed class BattleDirector : IGameplayEventListener, IDisposable
{
    // A choice of the port for a battle that shows no scene: it stops for this time.
    private const float MissingSceneSeconds = 1;

    private readonly BattleFlow _flow;
    private readonly BattleFighters _fighters;
    private readonly GameplayEventBus _events;
    private readonly IReadOnlyList<IFighterOrderSource?> _players;
    private readonly SuperSceneTable _scenes;
    private readonly SuperSceneSelector _selector;
    private readonly ISuperSceneStage? _stage;
    private readonly Seat?[] _seats = new Seat?[BattleSeats.Count];
    private readonly int[] _present;
    private SuperScene? _scene;
    private SuperAttackRequested? _superAttack;
    private float _superAttackLeft;

    /// <summary>What the game needs to direct a fighter, and the source the fighter has now.</summary>
    private sealed record Seat(FighterAiOrders Orders, FighterAiTargeting Targeting)
    {
        public IFighterOrderSource? Source { get; set; }
    }

    /// <param name="fighters">The fighters of all the seats of the battle.</param>
    /// <param name="players">The orders of the player of each team; null for a team of the AI.</param>
    /// <param name="random">Makes the choices of the AI; a fixed one always gives the same.</param>
    /// <param name="stage">Shows the super attacks; null for a battle nobody sees.</param>
    public BattleDirector(BattleFlow flow, BattleFighters fighters, GameplayEventBus events, IReadOnlyList<IFighterOrderSource?> players,
        BattleAiData ai, SuperSceneTable scenes, Random random, ISuperSceneStage? stage = null)
    {
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(ai);
        ArgumentNullException.ThrowIfNull(scenes);
        ArgumentNullException.ThrowIfNull(random);
        _flow = flow;
        _fighters = fighters;
        _events = events;
        _players = players;
        _scenes = scenes;
        _selector = new SuperSceneSelector(scenes);
        _stage = stage;
        _present = [.. Enumerable.Range(0, BattleSeats.Count).Where(flow.Roster.IsPresent)];
        foreach (int seat in _present)
        {
            var orders = new FighterAiOrders(new FighterAi(ai.Settings, ai.Variants, ai.Profiles,
                (int)flow.Roster.Configuration.Difficulty, flow.Roster.CharacterOf(seat), new Random(random.Next())));
            _seats[seat] = new Seat(orders, new FighterAiTargeting(seat % BattleSeats.TeamSize, ai.Settings.RetaliationSeconds));
        }

        events.Register(this);
        flow.SuperAttackStarted += StartSuperAttack;
        if (stage is not null)
            stage.Finished += EndSuperAttack;
    }

    private BattleRoster Roster => _flow.Roster;

    /// <summary>The fighters read their orders: before, and after the last one fell, they get none.</summary>
    private bool AreOrdersGiven => _flow.Phase is BattlePhase.Fighting or BattlePhase.KnockOut;

    /// <summary>Lets the battle go on for one step.</summary>
    public void Update(float seconds)
    {
        foreach (int seat in _present)
            _fighters.SetSuspended(seat, _flow.AreFightersSuspended || !Roster.IsStanding(seat));
        foreach (int seat in _present)
            Direct(seat, _seats[seat]!, seconds);
        _fighters.Update(seconds);
        if (_superAttack is not null && _stage is null && (_superAttackLeft -= seconds) <= 0)
            EndSuperAttack();
        _flow.Update(seconds, _fighters.Time);
    }

    public void OnGameplayEvent(IGameplayEvent gameplayEvent)
    {
        if (gameplayEvent is not IBattleEvent battleEvent)
            return;
        _flow.Receive(battleEvent);
        switch (battleEvent)
        {
            case HitLanded hit:
                _seats[hit.Target]!.Targeting.HitBy(hit.Attacker % BattleSeats.TeamSize, IsActive(hit.Target));
                break;
            case AssistRequested request:
                CallAssist(request.Fighter);
                break;
        }
    }

    public void Dispose()
    {
        _events.Unregister(this);
        _flow.SuperAttackStarted -= StartSuperAttack;
        if (_stage is not null)
            _stage.Finished -= EndSuperAttack;
    }

    private bool IsActive(int seat) => Roster.ActiveOf(BattleRoster.SideOf(seat)) == seat;

    private IFighterOrderSource? PlayerOf(BattleSide side) => _players[(int)side];

    private void Direct(int seat, Seat ai, float seconds)
    {
        BattleSide side = BattleRoster.SideOf(seat), other = BattleRoster.Opposite(side);
        bool isActive = IsActive(seat);
        IFighterOrderSource source = !AreOrdersGiven || !Roster.IsStanding(seat) ? IdleOrderSource.Instance
            : isActive ? PlayerOf(side) ?? ai.Orders : ai.Orders;
        if (source != ai.Source)
            _fighters.SetOrderSource(seat, ai.Source = source);

        if (!Roster.IsStanding(seat) || Roster.StandingCount(other) == 0)
            return;

        // The fighters of a player keep the target the player chose.
        if (AreOrdersGiven && PlayerOf(side) is null)
            Roster.Aim(seat, Opponents(other) + ProposedTarget(seat, ai, other, isActive, seconds));

        FighterSnapshot state = _fighters.StateOf(seat);
        int target = Roster.TargetOf(seat);
        if (target != state.Target && (_fighters.CanChangeTarget(seat) || !Roster.IsStanding(state.Target)))
            _fighters.SetTarget(seat, target);
        else
            target = state.Target;
        ai.Orders.IsActive = isActive;
        ai.Orders.IsOpponentPlayer = IsActive(target) && PlayerOf(other) is not null;
    }

    private int ProposedTarget(int seat, Seat ai, BattleSide other, bool isActive, float seconds)
    {
        FighterStatus status = _fighters.StateOf(seat).Status;
        Span<bool> standing = stackalloc bool[BattleSeats.TeamSize];
        for (int rank = 0; rank < standing.Length; rank++)
            standing[rank] = Roster.IsStanding(Opponents(other) + rank);
        return ai.Targeting.Update(standing, Roster.ActiveOf(other) - Opponents(other), isActive,
            isFree: status.Condition == FighterCondition.Able && !status.IsAttacking, seconds);
    }

    private static int Opponents(BattleSide side) => (int)side * BattleSeats.TeamSize;

    /// <summary>The free teammate with the most ki comes (FUN_8004c3e0 @ 0x8004C3E0).</summary>
    private void CallAssist(int fighter)
    {
        int target = _fighters.StateOf(fighter).Target;
        IEnumerable<int> teammates = _present
            .Where(seat => seat != fighter && BattleSeats.TeamOf(seat) == BattleSeats.TeamOf(fighter) && Roster.IsStanding(seat))
            .OrderByDescending(seat => _fighters.StateOf(seat).Ki);
        foreach (int teammate in teammates)
        {
            if (_fighters.Assist(teammate, target))
                return;
        }
    }

    private void StartSuperAttack(SuperAttackRequested request)
    {
        int[] teammates = [.. _present.Where(seat => seat != request.Attacker && BattleSeats.TeamOf(seat) == BattleSeats.TeamOf(request.Attacker))
            .Select(Roster.CharacterOf)];
        _scene = _selector.Next(Roster.CharacterOf(request.Attacker), teammates);
        _superAttack = request;
        _superAttackLeft = MissingSceneSeconds;
        _fighters.ResetCombos();
        _stage?.Start(_scene, request.Attacker, request.Target);
    }

    private void EndSuperAttack()
    {
        if (_superAttack is not { } request || _scene is not { } scene)
            return;
        _superAttack = null;
        _scene = null;
        new SuperSceneOutcome(_scenes, scene, Roster.CharacterOf(request.Attacker), request.Attacker, request.Target, _present).Apply(_fighters);
        _events.Publish(new SuperAttackFinished(_fighters.Time));
    }
}

/// <summary>The documents of the AI.</summary>
public sealed record BattleAiData(FighterAiSettings Settings, FighterAiVariants Variants, FighterAiProfileTable Profiles);
