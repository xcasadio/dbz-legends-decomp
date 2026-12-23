using CasaEngine.Framework.AI.Messaging;
using CasaEngine.Framework.AI.StateMachines;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

public enum FlightState
{
    Idle,
    Forward,
    Back,
    Dash,
    Charge,
    Exhausted,
}

/// <summary>
/// The rules of the flight of one fighter: it turns orders into a state and into a wanted movement. It moves nothing itself.
/// The length of the updates only rounds the moments when a state changes.
/// </summary>
public sealed class FighterFlight
{
    // Under this length, a direction or a way to go is not one.
    private const float Tolerance = 0.01f;

    private readonly BattleFlightSettings _settings;
    private readonly FighterFlightStats _stats;
    private readonly FiniteStateMachine<FighterFlight> _states;
    private readonly StateBase[] _all;
    private readonly Dash _dash = new();

    private FlightSituation _situation;
    private DashSide _dashSide;

    // Against a wall, going back ends until the order is given again.
    private bool _isBackRefused;

    /// <param name="facing">The horizontal direction the fighter looks to, until it sees an opponent somewhere else than
    /// just above or below.</param>
    public FighterFlight(BattleFlightSettings settings, FighterFlightStats stats, Vector3 facing)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        if (!TryHorizontal(facing, out Vector3 direction))
            throw new ArgumentException("The fighter needs a horizontal direction to look to.", nameof(facing));

        _settings = settings;
        _stats = stats;
        Facing = direction;
        Energy = new FighterEnergy(settings, stats);
        // In the order of FlightState.
        _all = [new Standing(FlightState.Idle), new Forward(), new Back(), _dash, new Standing(FlightState.Charge), new Standing(FlightState.Exhausted)];
        _states = new FiniteStateMachine<FighterFlight>(this) { CurrentState = _all[(int)FlightState.Idle] };
    }

    public FighterEnergy Energy { get; }

    public FlightState State => ((StateBase)_states.CurrentState).Id;

    /// <summary>The state before this one: some animations depend on it.</summary>
    public FlightState PreviousState { get; private set; }

    /// <summary>A dash is not over.</summary>
    public bool IsDashing => State == FlightState.Dash && !_dash.IsOver;

    /// <summary>The horizontal direction of the opponent.</summary>
    public Vector3 Facing { get; private set; }

    public FlightMotion Motion { get; private set; }

    private float SpeedFactor => Energy.HasAura ? _settings.AuraSpeedFactor : 1;

    /// <summary>Applies the orders for <paramref name="seconds"/>, and returns the movement to make during this time.</summary>
    public FlightMotion Update(in FlightOrders orders, in FlightSituation situation, float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        _situation = situation;
        Face(situation.OpponentPosition - situation.Position);

        FlightState next = Decide(orders);
        // A dash can follow another one.
        if (next != State || (next == FlightState.Dash && _dash.IsOver))
        {
            PreviousState = State;
            _states.Transition(_all[(int)next]);
        }

        _states.Update(seconds);
        Energy.Update(seconds, isCharging: State == FlightState.Charge);
        return Motion;
    }

    /// <summary>Turns the fighter to a direction, unless it is just above or below.</summary>
    public void Face(Vector3 way)
    {
        if (TryHorizontal(way, out Vector3 facing))
            Facing = facing;
    }

    /// <summary>Another action takes the place of the flight: a dash does not go on after it.</summary>
    public void Interrupt()
    {
        if (State == FlightState.Idle)
            return;
        PreviousState = State;
        _states.Transition(_all[(int)FlightState.Idle]);
        Motion = FlightMotion.Stop;
    }

    private FlightState Decide(in FlightOrders orders)
    {
        if (!orders.Back || orders.BackPressed)
            _isBackRefused = false;
        if (Energy.IsExhausted)
            return FlightState.Exhausted;

        bool hadAura = Energy.HasAura;
        bool isDashing = IsDashing;
        SwitchAura(orders);
        if (isDashing && !_situation.IsBlocked && (Energy.HasAura || !hadAura))
            return FlightState.Dash;

        // Holding the button of the ki is enough for a dash, which lights the aura.
        if (!isDashing && orders.Dash is { } side && (Energy.HasAura || orders.Power))
        {
            _dashSide = side;
            Energy.SetAura(true);
            return FlightState.Dash;
        }

        if (orders.Forward)
            return (Goal() - _situation.Position).Length() > Tolerance ? FlightState.Forward : FlightState.Idle;
        if (orders.Back)
        {
            _isBackRefused |= State == FlightState.Back && _situation.IsBlocked;
            return _isBackRefused ? FlightState.Idle : FlightState.Back;
        }

        return orders.Power && !Energy.HasAura ? FlightState.Charge : FlightState.Idle;
    }

    private void SwitchAura(in FlightOrders orders)
    {
        if (Energy.HasAura)
        {
            if (orders.PowerPressed)
                Energy.SetAura(false);
        }
        else if ((orders.Power && (orders.ForwardPressed || orders.BackPressed))
                 || (orders.PowerPressed && State is FlightState.Forward or FlightState.Back))
        {
            Energy.SetAura(true);
        }
    }

    /// <summary>Where "forward" goes: in front of the opponent, at the same height.</summary>
    private Vector3 Goal() => _situation.OpponentPosition - Facing * _settings.ApproachDistance;

    private FlightMotion Fly(Vector3 direction, float speed)
        => new(direction, speed * SpeedFactor, speed * SpeedFactor / _settings.AccelerationSeconds);

    private static bool TryHorizontal(Vector3 vector, out Vector3 direction)
    {
        direction = new Vector3(vector.X, 0, vector.Z);
        if (direction.Length() <= Tolerance)
            return false;
        direction.Normalize();
        return true;
    }

    private abstract class StateBase(FlightState id) : IState<FighterFlight>
    {
        public FlightState Id => id;
        public string Name { get; } = id.ToString();

        public virtual void Enter(FighterFlight fighter)
        {
        }

        public void Exit(FighterFlight fighter)
        {
        }

        public abstract void Update(FighterFlight fighter, float seconds);

        public bool HandleMessage(FighterFlight fighter, Message message) => false;
    }

    /// <summary>The fighter stays where it is, also in the air.</summary>
    private sealed class Standing(FlightState id) : StateBase(id)
    {
        public override void Update(FighterFlight fighter, float seconds) => fighter.Motion = FlightMotion.Stop;
    }

    private sealed class Forward() : StateBase(FlightState.Forward)
    {
        public override void Update(FighterFlight fighter, float seconds)
        {
            Vector3 way = fighter.Goal() - fighter._situation.Position;
            float distance = way.Length();
            FlightMotion motion = fighter.Fly(way / distance, fighter._stats.ForwardSpeed);
            // The last update ends on the goal.
            fighter.Motion = distance <= motion.Speed * seconds ? new FlightMotion(motion.Direction, distance / seconds, null) : motion;
        }
    }

    private sealed class Back() : StateBase(FlightState.Back)
    {
        public override void Update(FighterFlight fighter, float seconds)
            => fighter.Motion = fighter.Fly(-fighter.Facing, fighter._stats.BackSpeed);
    }

    private sealed class Dash() : StateBase(FlightState.Dash)
    {
        private float _secondsLeft;
        private Vector3 _direction;

        public bool IsOver => _secondsLeft <= 0;

        public override void Enter(FighterFlight fighter)
        {
            _secondsLeft = fighter._settings.DashSeconds;
            float slope = MathHelper.ToRadians(fighter._settings.BackDashDegrees);
            _direction = fighter._dashSide == DashSide.Back
                ? -fighter.Facing * MathF.Cos(slope) + Vector3.Up * MathF.Sin(slope)
                : Vector3.Up;
        }

        public override void Update(FighterFlight fighter, float seconds)
        {
            // The last update only has the end of the dash.
            float length = fighter._settings.DashSpeed * Math.Min(_secondsLeft, seconds);
            Vector3 way = fighter._dashSide is DashSide.Left or DashSide.Right ? WayAround(fighter, length) : _direction * length;
            float distance = way.Length();
            fighter.Motion = new FlightMotion(way / distance, distance / seconds, null);
            _secondsLeft -= seconds;
        }

        /// <summary>
        /// The straight way to the place the fighter reaches after <paramref name="length"/> on its curve. The place is
        /// exact, so the length of the updates does not change the curve.
        /// </summary>
        private static Vector3 WayAround(FighterFlight fighter, float length)
        {
            Vector3 right = Vector3.Cross(fighter.Facing, Vector3.Up);
            Vector3 side = fighter._dashSide == DashSide.Right ? right : -right;
            Vector3 fromOpponent = fighter._situation.Position - fighter._situation.OpponentPosition;
            float distance = new Vector2(fromOpponent.X, fromOpponent.Z).Length();
            // Just above or below the opponent, there is nothing to turn around yet.
            if (distance <= Tolerance)
                return side * length;

            // A constant angle with the circle is a logarithmic spiral.
            (float sine, float cosine) = MathF.SinCos(MathHelper.ToRadians(fighter._settings.SideDashDegrees));
            float newDistance = distance + length * sine;
            float turn = sine == 0 ? length / distance : cosine / sine * MathF.Log(newDistance / distance);
            return fighter.Facing * (distance - newDistance * MathF.Cos(turn)) + side * (newDistance * MathF.Sin(turn));
        }
    }
}
