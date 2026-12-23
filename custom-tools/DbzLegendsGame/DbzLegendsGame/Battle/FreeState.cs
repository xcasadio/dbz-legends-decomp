using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The fighter flies, charges its ki or stays: the rules of the flight decide.</summary>
internal sealed class FreeState : CombatState
{
    private static readonly FighterActionSet Exhausted = FighterActionSet.Of(FighterAction.Stay);
    private static readonly FighterActionSet Dashing = FighterActionSet.Of(FighterAction.Stay, FighterAction.Dash);

    private FlightState _flight;
    private FlightOrders _orders;
    private bool _isExhausted;

    public override FighterAction Action => _flight switch
    {
        FlightState.Forward => FighterAction.Forward,
        FlightState.Back => FighterAction.Back,
        FlightState.Dash => FighterAction.Dash,
        FlightState.Charge => FighterAction.Charge,
        _ => FighterAction.Stay,
    };

    public override FighterCondition Condition => _isExhausted ? FighterCondition.Exhausted : FighterCondition.Able;

    public static FighterActionSet Actions(FighterCombat fighter)
    {
        ReadOnlySpan<FighterAction> all =
        [
            FighterAction.Stay, FighterAction.Forward, FighterAction.Back, FighterAction.Charge, FighterAction.Dash,
            FighterAction.Strike, FighterAction.LaunchUp, FighterAction.LaunchDown, FighterAction.LaunchForward,
            FighterAction.Guard,
            FighterAction.Shoot,
        ];
        return FighterActionSet.Of(fighter.HasVolley ? all : all[..^1]);
    }

    public override FighterActionSet Allowed(FighterCombat fighter)
    {
        if (fighter.Flight.Energy.IsExhausted || fighter.Ki < fighter.FlightSettings.ExhaustionKi)
            return Exhausted;
        if (fighter.IsHeldByOpponent)
            return default;
        return fighter.Flight.IsDashing ? Dashing : Actions(fighter);
    }

    public override void Order(FighterCombat fighter, in FighterOrders orders)
    {
        _orders = default;
        if (fighter.TryStart(orders))
            return;
        if (fighter.IsHeldByOpponent)
            return;

        _orders = orders.Flight;
        if (orders.Aura is { } aura && !fighter.Flight.Energy.IsExhausted)
            fighter.Flight.Energy.SetAura(aura);
    }

    public override void Enter(FighterCombat fighter) => _isExhausted = fighter.Flight.Energy.IsExhausted;

    public override void Exit(FighterCombat fighter) => fighter.Flight.Interrupt();

    public override void Update(FighterCombat fighter, float seconds)
    {
        IFighterBody body = fighter.Body;
        bool wasDashing = fighter.Flight.IsDashing;
        FlightState before = _flight;
        fighter.Motion = fighter.Flight.Update(_orders, new FlightSituation(body.Position, fighter.Opponent.Body.Position, body.IsBlocked), seconds);
        _flight = fighter.Flight.State;
        _isExhausted = fighter.Flight.Energy.IsExhausted;
        // A dash can follow another one.
        if (before == FlightState.Dash && !wasDashing && fighter.Flight.IsDashing)
            fighter.Restarted();
    }
}
