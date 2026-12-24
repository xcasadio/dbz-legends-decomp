using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>A fighter that only flies, in an empty arena.</summary>
internal sealed class FlyingBody
{
    private readonly float _seconds;
    private readonly ArenaBody _body;

    public FlyingBody(int rate, Vector3 position, Vector3 opponent, FighterFlightStats? stats = null, bool aura = false, bool hasLimits = true)
    {
        _seconds = 1f / rate;
        _body = new ArenaBody(position, hasLimits);
        Opponent = opponent;
        Flight = new FighterFlight(FlightValues.Settings, stats ?? FlightValues.First, Vector3.UnitX);
        Flight.Energy.SetAura(aura);
    }

    public FighterFlight Flight { get; }
    /// <summary>Set by what moves the fighter besides its flight.</summary>
    public Vector3 Position { get => _body.Position; set => _body.Position = value; }
    public Vector3 Opponent { get; set; }
    public double Time { get; private set; }

    public float OpponentDistance => Vector3.Distance(Position, Opponent);

    public void Update(FlightOrders orders)
    {
        _body.Move(Flight.Update(orders, new FlightSituation(Position, Opponent, _body.IsBlocked), _seconds), _seconds);
        Time += _seconds;
    }

    public void Hold(FlightOrders orders, double seconds)
    {
        for (double end = Time + seconds - _seconds / 2; Time < end;)
            Update(orders);
    }

    /// <summary>Gives the first orders once, then holds the others until the state ends; returns the time it took.</summary>
    public double RunState(FlightOrders first, FlightOrders held = default)
    {
        double start = Time;
        Update(first);
        FlightState state = Flight.State;
        while (true)
        {
            double end = Time;
            if (end - start > 30)
                throw new InvalidOperationException($"The state {state} did not end.");
            Update(held);
            if (Flight.State != state)
                return end - start;
        }
    }
}
