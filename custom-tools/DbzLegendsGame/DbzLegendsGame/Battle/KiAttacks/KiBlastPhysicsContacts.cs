using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Application.Components.Physics;
using CasaEngine.Framework.Physics;
using CasaEngine.Framework.Scene.Entities;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Finds what a blast meets in the physics of the world, with a small sphere.</summary>
public sealed class KiBlastPhysicsContacts : IKiBlastContacts, IDisposable
{
    /// <summary>The stage and the bodies of the fighters, not the volumes of their blows.</summary>
    public static readonly uint Channels = ChannelMask.FromChannel(CollisionChannels.WorldStatic)
                                           | ChannelMask.FromChannel(CollisionChannels.WorldDynamic)
                                           | ChannelMask.FromChannel(CollisionChannels.Pawn);

    private readonly IPhysicsWorld _physics;
    private readonly Func<Entity, int?> _seatOf;
    private readonly PhysicsQueryShape _shape;
    private readonly List<HitResult> _results = [];

    /// <param name="seatOf">The seat of the fighter an entity is, or null when it is not one.</param>
    public KiBlastPhysicsContacts(IPhysicsWorld physics, float radius, Func<Entity, int?> seatOf)
    {
        ArgumentNullException.ThrowIfNull(physics);
        ArgumentNullException.ThrowIfNull(seatOf);
        _physics = physics;
        _seatOf = seatOf;
        _shape = physics.CreateQueryShape(new Sphere { Radius = radius }, Vector3.One);
    }

    public KiBlastContact? Find(Vector3 from, Vector3 to, SeatSet ignored)
    {
        _results.Clear();
        // The body of a fighter that a script moves does not push anything: the engine counts it as a trigger.
        _physics.ShapeSweepPenetrating(_shape, Matrix.CreateTranslation(from), Matrix.CreateTranslation(to), _results, Channels, hitTriggers: true);

        KiBlastContact? first = null;
        foreach (HitResult result in _results)
        {
            if (first is { } found && found.Fraction <= result.HitFraction)
                continue;

            int? seat = result.Collider?.Owner is { } entity ? _seatOf(entity) : null;
            if (seat is not { } fighter || !ignored.Contains(fighter))
                first = new KiBlastContact(seat, result.HitFraction);
        }

        return first;
    }

    public void Dispose() => _shape.Dispose();
}
