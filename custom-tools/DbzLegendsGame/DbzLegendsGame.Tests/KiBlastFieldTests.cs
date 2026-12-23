using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Application.Components.Physics;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Physics;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class KiBlastFieldTests
{
    private readonly FixedHits _hits = new(_ => KiBlastResponse.Hit);
    private readonly List<Entity> _entities = [];
    private readonly List<Vector3> _impacts = [];

    private KiBlastField Field(IKiBlastContacts contacts, int capacity)
        => new(new World(), Guid.NewGuid(), KiAttackValues.Settings, contacts, _hits, new Random(1), capacity, _impacts.Add, _entities.Add);

    private static KiBlastAim Aim(Vector3 position) => new(position, Vector3.UnitX);

    [Fact]
    public void A_blast_is_shown_while_it_flies_and_then_used_again()
    {
        KiBlastField field = Field(new PlaneContacts(), 1);
        Entity entity = Assert.Single(_entities);
        Assert.False(entity.IsVisible);

        field.Launch(0, 1, Aim(Vector3.Zero), 0, 0);
        Assert.True(entity.IsVisible);
        Assert.Equal(1, field.FlyingCount);

        field.Update(KiAttackValues.Settings.BlastSeconds + 0.01f, 0);
        Assert.False(entity.IsVisible);
        Assert.Equal(0, field.FlyingCount);
        Assert.Empty(_impacts);

        field.Launch(0, 1, Aim(Vector3.Zero), 0, 3);
        Assert.Equal(1, field.Capacity);
        field.Launch(0, 1, Aim(Vector3.Zero), 0, 3);
        Assert.Equal(2, field.Capacity);
    }

    [Fact]
    public void A_blast_that_left_during_the_update_is_already_on_its_way()
    {
        KiBlastField field = Field(new PlaneContacts(), 1);
        field.Launch(0, 1, Aim(new Vector3(5, 45, 0)), 0.02f, 1);

        Vector3 place = _entities[0].RootComponent.LocalPosition;
        Assert.Equal(5 + KiAttackValues.Settings.BlastSpeed * 0.02f, place.X, 0.01);
        Assert.Equal(45, place.Y);
    }

    [Fact]
    public void Only_a_blast_that_touches_a_fighter_has_an_impact()
    {
        KiBlastField field = Field(new PlaneContacts((3, 100), (null, 50)), 1);
        field.Launch(0, 1, Aim(new Vector3(60, 45, 0)), 0, 0);
        field.Launch(0, 1, Aim(Vector3.Zero), 0, 0);
        field.Update(0.5f, 0);

        Assert.Equal(new Vector3(100, 45, 0), Assert.Single(_impacts));
        Assert.Single(_hits.Hits);
        Assert.Equal(0, field.FlyingCount);
    }

    [Fact]
    public void Every_blast_can_be_stopped_without_an_effect()
    {
        KiBlastField field = Field(new PlaneContacts(), 0);
        for (int i = 0; i < 10; i++)
            field.Launch(i % 6, 1, Aim(Vector3.Zero), 0, 0);
        field.StopAll();

        Assert.Equal(0, field.FlyingCount);
        Assert.All(_entities, entity => Assert.False(entity.IsVisible));
        Assert.Empty(_impacts);
    }

    [Fact]
    public void Six_full_volleys_fly_without_allocating()
    {
        using var physics = new PhysicsWorld(useExternalViewManagement: true);
        using var contacts = new KiBlastPhysicsContacts(physics, KiAttackValues.Settings.BlastRadius, _ => null);
        KiBlastField field = Field(contacts, 180);
        for (int i = 0; i < 180; i++)
            field.Launch(i % 6, 1, Aim(new Vector3(0, 45, i)), 0, 0);
        // The first update may prepare what the next ones use again.
        field.Update(1 / 60f, 0);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 1; i < 60; i++)
            field.Update(1 / 60f, i / 60f);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(180, field.FlyingCount);
        Assert.Equal(180, field.Capacity);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void A_fighter_shoots_from_its_hand_at_the_opponent_it_faces()
    {
        FighterSnapshot StateOf(int seat) => new()
        {
            Seat = seat,
            Position = seat == 0 ? Vector3.Zero : new Vector3(0, 0, -200),
            Status = default,
            Ki = 0,
            Health = 1,
            Target = seat == 0 ? 3 : 0,
        };
        var events = new GameplayEventBus();
        var shots = new Listener();
        events.Register(shots);
        KiBlastField field = Field(new PlaneContacts(), 1);
        var launcher = new FighterKiBlastLauncher(0, KiAttackValues.Settings, KiAttackValues.First, StateOf, () => 4, field, events);

        launcher.Release(0.5f, 10);
        launcher.Launch(new KiBlastShot(Vector3.Zero, 0));

        Assert.Equal(new ShotsRequested(4, 0, 0.5f, 10), Assert.Single(shots.Events));
        Vector3 place = _entities[0].RootComponent.LocalPosition;
        Assert.Equal(-KiAttackValues.First.LevelHand.Forward, place.Z, 0.01);
        Assert.Equal(KiAttackValues.First.LevelHand.Height, place.Y, 0.01);
    }
}

internal sealed class Listener : IGameplayEventListener
{
    public List<IGameplayEvent> Events { get; } = [];

    public void OnGameplayEvent(IGameplayEvent gameplayEvent) => Events.Add(gameplayEvent);
}
