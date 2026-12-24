using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The body of a fighter, moved by the character controller of its entity, in its flying mode.</summary>
public sealed class FighterBody : IFighterBody
{
    // The controller wants a finite acceleration: this one reaches any speed of the game in a few microseconds.
    private const float AtOnce = 1e9f;

    // The part of the wanted movement under which the body counts as blocked.
    private const float BlockedPart = 0.05f;

    // The controller stops the body at the ground to a fraction of a unit.
    private const float GroundTolerance = 0.5f;

    private readonly SceneComponent _root;
    private readonly CharacterControllerComponent _controller;

    /// <exception cref="InvalidOperationException">The entity has no root, collision volume or character controller.</exception>
    public FighterBody(Entity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _controller = entity.GetRequiredComponent<CharacterControllerComponent>();
        _controller.ValidateDependencies();
        _controller.SetMovementMode(CharacterMovementMode.Flying);
        _root = entity.RootComponent;
    }

    /// <summary>The root of the entity, at the point between the feet.</summary>
    public SceneComponent Root => _root;

    public Vector3 Position => _root.Position;

    public bool IsBlocked
    {
        get
        {
            Vector3 wanted = _controller.LastRequestedDisplacement;
            return _controller.LastContact.ContactNormal != Vector3.Zero
                   && Vector3.Dot(_controller.LastActualDisplacement, wanted) < wanted.LengthSquared() * BlockedPart;
        }
    }

    public bool IsOnGround => Position.Y <= GroundTolerance;

    /// <summary>Gives the order of the next step of the controller, which is the one that moves.</summary>
    public void Move(in FlightMotion motion, float seconds)
    {
        if (motion.Direction == Vector3.Zero)
        {
            _controller.Stop();
            return;
        }

        _controller.Settings.MaxFlyingSpeed = motion.Speed;
        _controller.Settings.FlyingAcceleration = motion.Acceleration ?? AtOnce;
        _controller.SetMoveIntent(motion.Direction);
    }

    public void Teleport(Vector3 position)
    {
        _controller.Stop();
        _controller.Teleport(position);
        // Without this the fighter would be drawn on its way from one place to the other.
        _root.ResetInterpolation();
    }

    /// <summary>Turns the fighter: the forward of an entity is -Z. Its volume does not turn.</summary>
    public void Face(Vector3 direction)
        => _root.LocalOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-direction.X, -direction.Z));
}
