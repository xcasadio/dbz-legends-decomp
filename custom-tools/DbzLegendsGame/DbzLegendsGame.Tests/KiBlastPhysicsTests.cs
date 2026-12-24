using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Application.Components.Physics;
using CasaEngine.Framework.Physics;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The blasts in the real physics of the engine.</summary>
public sealed class KiBlastPhysicsTests : IDisposable
{
    private const float BodyRadius = 15;

    private readonly PhysicsWorld _physics = new(useExternalViewManagement: true);
    private readonly Dictionary<Entity, int> _seats = [];
    private readonly List<IDisposable> _bodies = [];
    private readonly FixedHits _hits = new(_ => KiBlastResponse.Hit);

    public void Dispose()
    {
        foreach (IDisposable body in _bodies)
            body.Dispose();
        _physics.Dispose();
    }

    private void AddFighter(int seat, Vector3 position, int profile = CollisionProfileIds.Pawn)
    {
        var body = new CollisionComponent();
        _seats.Add(new Entity { RootComponent = body }, seat);
        Matrix place = Matrix.CreateTranslation(position + new Vector3(0, 40, 0));
        _bodies.Add(_physics.AddGhostObject(new Capsule { Radius = BodyRadius, Length = 50 }, Vector3.One, ref place, body, profile));
    }

    private void AddWall(float x)
    {
        Matrix place = Matrix.CreateTranslation(x, 0, 0);
        _bodies.Add(_physics.AddStaticObject(new Box { Size = new Vector3(10, 4000, 4000) }, Vector3.One, ref place, new object(),
            new PhysicsDefinition { PhysicsType = PhysicsType.Static }, CollisionProfileIds.WorldStatic));
    }

    private KiBlastProjectile Fly(int rate, Vector3 position, Vector3 direction)
    {
        using var contacts = new KiBlastPhysicsContacts(
            _physics, KiAttackValues.Settings.BlastRadius, entity => _seats.TryGetValue(entity, out int seat) ? seat : null);
        var blast = new KiBlastProjectile(KiAttackValues.Settings, contacts, _hits, new Random(1));
        blast.Launch(0, 1, position, Vector3.Normalize(direction));
        for (int i = 0; i < 3 * rate; i++)
            blast.Update(1f / rate, i / (float)rate);
        return blast;
    }

    [Theory]
    [InlineData(10)]
    [InlineData(60)]
    [InlineData(144)]
    public void A_blast_touches_the_opponent_behind_a_teammate(int rate)
    {
        AddFighter(0, Vector3.Zero);
        AddFighter(1, new Vector3(100, 0, 0));
        AddFighter(3, new Vector3(400, 0, 0));
        Fly(rate, new Vector3(30, 45, 0), Vector3.UnitX);

        HitRequest hit = Assert.Single(_hits.Hits);
        Assert.Equal(3, hit.Target);
        // The sphere of the blast touches the capsule from outside.
        Assert.Equal(400 - BodyRadius - 1, hit.Position.X, 0.5);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(144)]
    public void The_ground_stops_a_blast(int rate)
    {
        // The arenas have no volume: the ground is the height 0.
        AddFighter(0, Vector3.Zero);
        KiBlastProjectile blast = Fly(rate, new Vector3(30, 45, 0), new Vector3(1, -1, 0));

        Assert.Equal(KiBlastEnd.Stage, blast.End);
        Assert.Equal(0, blast.Position.Y, 0.01);
        Assert.Empty(_hits.Hits);
    }

    [Fact]
    public void A_fighter_above_the_ground_is_touched_first()
    {
        AddFighter(3, new Vector3(60, 0, 0));
        Fly(10, new Vector3(30, 45, 0), new Vector3(1, -1, 0));

        Assert.Equal(3, Assert.Single(_hits.Hits).Target);
    }

    [Fact]
    public void The_walls_of_an_arena_do_not_stop_a_blast()
    {
        AddWall(100);
        AddFighter(3, new Vector3(200, 0, 0));
        Fly(60, new Vector3(30, 45, 0), Vector3.UnitX);

        Assert.Equal(3, Assert.Single(_hits.Hits).Target);
    }

    [Fact]
    public void The_volume_of_a_blow_does_not_stop_a_blast()
    {
        AddFighter(3, new Vector3(200, 0, 0), CollisionProfileIds.AttackVolume);
        AddFighter(4, new Vector3(400, 0, 0));
        Fly(60, new Vector3(30, 45, 0), Vector3.UnitX);

        Assert.Equal(4, Assert.Single(_hits.Hits).Target);
    }
}
