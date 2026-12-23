using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>
/// A fighter in an empty arena, moved as the flying mode of the engine is specified (add-character-flying-movement): exact
/// acceleration in a straight line, sliding along the limits.
/// </summary>
internal sealed class FlyingBody
{
    public static readonly Vector3 ArenaMinimum = new(-480, 0, -480), ArenaMaximum = new(480, 768, 480);

    private readonly float _seconds;
    private readonly bool _hasLimits;
    private Vector3 _velocity;
    private bool _isBlocked;

    public FlyingBody(int rate, Vector3 position, Vector3 opponent, FighterFlightStats? stats = null, bool aura = false, bool hasLimits = true)
    {
        _seconds = 1f / rate;
        _hasLimits = hasLimits;
        Position = position;
        Opponent = opponent;
        Flight = new FighterFlight(FlightValues.Settings, stats ?? FlightValues.First, Vector3.UnitX);
        Flight.Energy.SetAura(aura);
    }

    public FighterFlight Flight { get; }
    /// <summary>Set by what moves the fighter besides its flight.</summary>
    public Vector3 Position { get; set; }
    public Vector3 Opponent { get; set; }
    public double Time { get; private set; }

    public float OpponentDistance => Vector3.Distance(Position, Opponent);

    public void Update(FlightOrders orders)
    {
        FlightMotion motion = Flight.Update(orders, new FlightSituation(Position, Opponent, _isBlocked), _seconds);
        Vector3 wanted = motion.Direction * motion.Speed;
        Vector3 move;
        if (motion.Acceleration is { } acceleration)
        {
            Vector3 change = wanted - _velocity;
            float rampSeconds = Math.Min(change.Length() / acceleration, _seconds);
            Vector3 reached = rampSeconds < _seconds ? wanted : _velocity + Vector3.Normalize(change) * acceleration * _seconds;
            move = (_velocity + reached) / 2 * rampSeconds + reached * (_seconds - rampSeconds);
            _velocity = reached;
        }
        else
        {
            _velocity = wanted;
            move = wanted * _seconds;
        }

        Vector3 target = Position + move;
        Vector3 allowed = _hasLimits ? Vector3.Clamp(target, ArenaMinimum, ArenaMaximum) : target;
        if (allowed.X != target.X)
            _velocity.X = 0;
        if (allowed.Y != target.Y)
            _velocity.Y = 0;
        if (allowed.Z != target.Z)
            _velocity.Z = 0;
        _isBlocked = allowed != target && Vector3.Dot(_velocity, motion.Direction) < motion.Speed * 0.05f;
        Position = allowed;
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
