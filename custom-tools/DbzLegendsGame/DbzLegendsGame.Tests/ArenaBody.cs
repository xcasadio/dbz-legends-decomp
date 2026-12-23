using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Tests;

/// <summary>
/// A body in an empty arena, moved as the flying mode of the engine is specified (add-character-flying-movement): exact
/// acceleration in a straight line, sliding along the limits.
/// </summary>
internal sealed class ArenaBody(Vector3 position, bool hasLimits = true) : IFighterBody
{
    public static readonly Vector3 Minimum = new(-480, 0, -480), Maximum = new(480, 768, 480);

    private Vector3 _velocity;

    /// <summary>Set by what moves the fighter besides its own movement, which goes on.</summary>
    public Vector3 Position { get; set; } = position;
    public bool IsBlocked { get; private set; }
    public bool IsOnGround => Position.Y <= Minimum.Y;

    public void Move(in FlightMotion motion, float seconds)
    {
        Vector3 wanted = motion.Direction * motion.Speed;
        Vector3 move;
        if (motion.Acceleration is { } acceleration)
        {
            Vector3 change = wanted - _velocity;
            float rampSeconds = Math.Min(change.Length() / acceleration, seconds);
            Vector3 reached = rampSeconds < seconds ? wanted : _velocity + Vector3.Normalize(change) * acceleration * seconds;
            move = (_velocity + reached) / 2 * rampSeconds + reached * (seconds - rampSeconds);
            _velocity = reached;
        }
        else
        {
            _velocity = wanted;
            move = wanted * seconds;
        }

        Vector3 target = Position + move;
        Vector3 allowed = hasLimits ? Vector3.Clamp(target, Minimum, Maximum) : new Vector3(target.X, Math.Max(target.Y, Minimum.Y), target.Z);
        if (allowed.X != target.X)
            _velocity.X = 0;
        if (allowed.Y != target.Y)
            _velocity.Y = 0;
        if (allowed.Z != target.Z)
            _velocity.Z = 0;
        IsBlocked = allowed != target && Vector3.Dot(_velocity, motion.Direction) < motion.Speed * 0.05f;
        Position = allowed;
    }

    public void Teleport(Vector3 position)
    {
        Position = position;
        _velocity = Vector3.Zero;
        IsBlocked = false;
    }
}
