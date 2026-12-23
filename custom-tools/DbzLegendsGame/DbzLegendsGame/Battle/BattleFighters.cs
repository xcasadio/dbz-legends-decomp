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
    }

    public float Time { get; private set; }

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

    private void ApplyBlows()
    {
        foreach (FighterCombat fighter in All)
            fighter.StateBeforeBlows = fighter.State;
        foreach ((CombatState state, HitRequest hit) in _blows)
        {
            Publish(new HitLanded(Time, hit.Attacker, hit.Target, hit.Attack, FighterReaction.None, hit.Position, 0));
            state.Touch(hasLanded: true);
        }

        _blows.Clear();
        foreach (FighterCombat fighter in All)
            fighter.StateBeforeBlows = null;
    }
}
