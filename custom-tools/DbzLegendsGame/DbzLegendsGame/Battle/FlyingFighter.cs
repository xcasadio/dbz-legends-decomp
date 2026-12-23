using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>A fighter that only flies, for the flight trial: the rules of the flight on a body, without blows.</summary>
public sealed class FlyingFighter
{
    private static readonly FighterActionSet Flights = FighterActionSet.Of(
        FighterAction.Stay, FighterAction.Forward, FighterAction.Back, FighterAction.Charge, FighterAction.Dash);

    private FlightState _state;
    private int _changes;

    public FlyingFighter(int seat, FighterFlight flight, FighterBody body, float health)
    {
        ArgumentNullException.ThrowIfNull(flight);
        ArgumentNullException.ThrowIfNull(body);
        Seat = seat;
        Flight = flight;
        Body = body;
        Health = health;
        Body.Face(flight.Facing);
    }

    public int Seat { get; }
    public FighterFlight Flight { get; }
    public FighterBody Body { get; }
    public float Health { get; }
    public IFighterOrderSource Orders { get; set; } = IdleOrderSource.Instance;

    /// <summary>Lets two fighters that face each other fly for one step. Both read the same moment.</summary>
    public static void UpdateDuel(FlyingFighter first, FlyingFighter second, float seconds)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        FighterSnapshot firstNow = first.Snapshot(second.Seat), secondNow = second.Snapshot(first.Seat);
        first.Update(firstNow, secondNow, seconds);
        second.Update(secondNow, firstNow, seconds);
    }

    public FighterSnapshot Snapshot(int target) => new()
    {
        Seat = Seat,
        Position = Body.Position,
        Status = new FighterStatus(ActionOf(Flight.State), Flight.Energy.IsExhausted ? FighterCondition.Exhausted : FighterCondition.Able, _changes),
        Ki = Flight.Energy.Ki,
        HasAura = Flight.Energy.HasAura,
        Health = Health,
        Target = target,
    };

    private void Update(in FighterSnapshot self, in FighterSnapshot opponent, float seconds)
    {
        FighterOrders orders = Orders.Read(
            new FighterView { Self = self, Opponent = opponent, Allowed = Flight.Energy.IsExhausted ? default : Flights }, seconds);
        if (orders.Aura is { } isLit)
            Flight.Energy.SetAura(isLit);
        FlightMotion motion = Flight.Update(orders.Flight, new FlightSituation(self.Position, opponent.Position, Body.IsBlocked), seconds);
        if (Flight.State != _state)
        {
            _state = Flight.State;
            _changes++;
        }

        Body.Face(Flight.Facing);
        Body.Move(motion, seconds);
    }

    private static FighterAction ActionOf(FlightState state) => state switch
    {
        FlightState.Forward => FighterAction.Forward,
        FlightState.Back => FighterAction.Back,
        FlightState.Dash => FighterAction.Dash,
        FlightState.Charge => FighterAction.Charge,
        _ => FighterAction.Stay,
    };
}
