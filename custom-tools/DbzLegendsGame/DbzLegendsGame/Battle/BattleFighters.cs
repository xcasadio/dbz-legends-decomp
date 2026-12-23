using CasaEngine.Framework.Gameplay;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The fighters of a battle and their rules, without anything to show. Each update reads the orders of everyone, then lets the
/// time pass, then applies the blows of this moment together.
/// </summary>
public sealed class BattleFighters
{
    private readonly SortedList<int, FighterCombat> _fighters = [];
    private readonly GameplayEventBus _events;
    private readonly List<(CombatState State, HitRequest Hit)> _blows = [];
    private readonly List<(int Fighter, int Other, Vector3 Step)> _crashes = [];

    public BattleFighters(BattleFlightSettings flight, BattleMeleeSettings melee, IBattleSpace space, GameplayEventBus events)
    {
        ArgumentNullException.ThrowIfNull(flight);
        ArgumentNullException.ThrowIfNull(melee);
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(events);
        FlightSettings = flight;
        Settings = melee;
        Space = space;
        _events = events;
        Hits = new HitResolver(this);
    }

    public float Time { get; private set; }

    /// <summary>The rules of the blows, for the ki blasts.</summary>
    public IHitResolver Hits { get; }

    internal BattleFlightSettings FlightSettings { get; }
    internal BattleMeleeSettings Settings { get; }
    internal IBattleSpace Space { get; }
    internal IList<FighterCombat> All => _fighters.Values;

    internal FighterCombat Fighter(int seat)
        => _fighters.TryGetValue(seat, out FighterCombat? fighter) ? fighter : throw new ArgumentOutOfRangeException(nameof(seat), seat, "Nobody has this seat.");

    /// <summary>Adds a fighter. All of them, targets included, must be there before the first update.</summary>
    public void Add(int seat, FighterSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentOutOfRangeException.ThrowIfNegative(seat);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(seat, BattleSeats.Count);
        if (setup.Target == seat)
            throw new ArgumentException("A fighter cannot be its own opponent.", nameof(setup));
        _fighters.Add(seat, new FighterCombat(this, seat, setup));
    }

    public FighterSnapshot StateOf(int seat) => Fighter(seat).Snapshot();

    /// <summary>The ki of a fighter, for its shots.</summary>
    public FighterEnergy EnergyOf(int seat) => Fighter(seat).Flight.Energy;

    /// <summary>The horizontal direction a fighter looks to.</summary>
    public Vector3 FacingOf(int seat) => Fighter(seat).Facing;

    /// <summary>Lets the battle go on for <paramref name="seconds"/>, and asks each body for its movement.</summary>
    public void Update(float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        FighterCombat[] active = [.. All];
        if (active.Length == 0)
            return;

        foreach (FighterCombat fighter in All)
            fighter.Show();
        FighterOrders[] orders = [.. active.Select(fighter => fighter.Orders.Read(fighter.View(), seconds))];
        for (int i = 0; i < active.Length; i++)
            active[i].Order(orders[i]);
        foreach (FighterCombat fighter in active)
            fighter.Update(seconds);
        Time += seconds;
        ApplyBlows();
        foreach (FighterCombat fighter in active)
            fighter.Body.Move(fighter.Motion, seconds);
    }

    internal void Publish(IBattleEvent battleEvent) => _events.Publish(battleEvent);

    internal void AddBlow(CombatState state, in HitRequest hit) => _blows.Add((state, hit));

    internal void AddCrash(int fighter, int other, Vector3 step) => _crashes.Add((fighter, other, step));

    private void ApplyBlows()
    {
        foreach (FighterCombat fighter in All)
            fighter.StateBeforeBlows = fighter.State;
        foreach ((int fighter, int other, Vector3 step) in _crashes)
            Crash(Fighter(fighter), Fighter(other), step);
        _crashes.Clear();
        foreach ((CombatState state, HitRequest hit) in _blows)
        {
            HitOutcome outcome = Hits.Resolve(hit with { Time = Time }).Outcome;
            if (outcome != HitOutcome.Ignored)
                state.Touch(hasLanded: outcome == HitOutcome.Landed);
        }

        _blows.Clear();
        foreach (FighterCombat fighter in All)
            fighter.StateBeforeBlows = null;
    }

    private void Crash(FighterCombat fighter, FighterCombat other, Vector3 step)
    {
        Vector3 push = Vector3.Normalize(step) * Settings.Reactions.StaggerPushSpeed;
        fighter.Stagger(FighterCondition.HitByStrike, Vector3.Zero, 0);
        if (other.State is not (KnockedOutState or EscapeState or ReactionState { IsProtected: true }))
            other.Stagger(FighterCondition.HitByStrike, push, Settings.Reactions.StaggerPushSeconds);
    }
}
