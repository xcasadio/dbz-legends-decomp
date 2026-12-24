using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The blows with the character controller of the engine, on the ground of an arena.</summary>
public sealed class MeleeWorldTests
{
    private const int Player = 0, Rival = 3;

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    private sealed class Orders : IFighterOrderSource
    {
        public FighterOrders Next { get; set; }

        public FighterOrders Read(in FighterView view, float seconds)
        {
            FighterOrders orders = Next;
            Next = default;
            return orders;
        }
    }

    private sealed class Duel : IDisposable, IGameplayEventListener
    {
        private readonly HeadlessWorld _world = new();
        private readonly BattleSpace _space = new();
        private readonly BattleSteps _steps;

        public Duel(float distance)
        {
            var ground = new CollisionComponent { LocalPosition = new Vector3(0, -BattleCollision.FighterSize / 2 - 50, 0) };
            ground.Fixtures.Add(new ColliderFixture(new Box { Size = new Vector3(3000, 100, 3000) }));
            _world.Add(new Entity { Name = "ground", RootComponent = ground });
            GameplayEventBus events = new();
            events.Register(this);
            Fighters = new BattleFighters(FlightValues.Settings, MeleeValues.Settings, _space, events, new Random(1));
            Add(Player, Vector3.Zero, Rival, Vector3.UnitX, PlayerOrders);
            Add(Rival, new Vector3(distance, 0, 0), Player, -Vector3.UnitX, new Orders());
            _steps = new BattleSteps(_world.World, Fighters.Update);
        }

        public BattleFighters Fighters { get; }
        public Orders PlayerOrders { get; } = new();
        public List<IGameplayEvent> Events { get; } = [];

        public void Run(double seconds, int rate) => _world.Run(seconds, rate);

        public void OnGameplayEvent(IGameplayEvent gameplayEvent) => Events.Add(gameplayEvent);

        public void Dispose()
        {
            _steps.Dispose();
            _world.Dispose();
        }

        private void Add(int seat, Vector3 place, int target, Vector3 facing, IFighterOrderSource orders)
        {
            var root = new TransformComponent { LocalPosition = place };
            var volume = new CollisionComponent();
            volume.PhysicsDefinition.PhysicsType = PhysicsType.Kinetic;
            volume.PhysicsDefinition.ProfileName = BattleCollision.FighterProfile;
            volume.Fixtures.Add(new ColliderFixture(new Box { Size = new Vector3(BattleCollision.FighterSize) }));
            root.AddChildComponent(volume);
            var entity = new Entity { Name = $"fighter-{seat}", RootComponent = root };
            var controller = new CharacterControllerComponent();
            controller.Settings.ProfileName = BattleCollision.FighterProfile;
            entity.AddComponent(controller);
            _world.Add(entity);
            var body = new FighterBody(entity);
            _space.Add(seat, body);
            Fighters.Add(seat, new FighterSetup
            {
                Flight = FlightValues.First, Melee = MeleeValues.First, Body = body, Orders = orders, Target = target,
                Health = 1600, Facing = facing,
            });
        }
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_strike_staggers_a_fighter_in_reach_and_not_a_far_one(int rate)
    {
        foreach ((float distance, int hits) in new[] { (60f, 1), (150f, 0) })
        {
            using var duel = new Duel(distance);
            duel.PlayerOrders.Next = new FighterOrders { Attack = FighterAction.Strike };
            duel.Run(0.3, rate);
            Assert.Equal(hits, duel.Events.OfType<HitLanded>().Count());
            Assert.Equal(hits == 1 ? FighterReaction.Stagger : FighterReaction.None, duel.Fighters.StateOf(Rival).Reaction);
        }
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_launch_throws_the_opponent_up_to_the_same_height_at_every_rate(int rate)
    {
        using var duel = new Duel(100);
        duel.PlayerOrders.Next = new FighterOrders { Attack = FighterAction.LaunchUp };
        duel.Run(1.2, rate);
        HitLanded hit = Assert.Single(duel.Events.OfType<HitLanded>());
        Assert.Equal(FighterReaction.LaunchedUp, hit.Reaction);
        float height = duel.Fighters.StateOf(Rival).Position.Y;
        Assert.InRange(height, 100, 768);
        // The same height at every rate, but for the step where the blow lands.
        Assert.Equal(ReferenceHeight(), height, 1f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_suspended_launch_stops_at_once_then_goes_on_to_the_same_height(int rate)
    {
        using var duel = new Duel(100);
        duel.PlayerOrders.Next = new FighterOrders { Attack = FighterAction.LaunchUp };
        duel.Run(0.7, rate);
        Assert.Equal(FighterReaction.LaunchedUp, duel.Fighters.StateOf(Rival).Reaction);
        Suspend(true);
        Vector3 place = duel.Fighters.StateOf(Rival).Position;
        duel.Run(0.5, rate);
        Assert.Equal(place, duel.Fighters.StateOf(Rival).Position);
        Assert.InRange(place.Y, 1, ReferenceHeight() - 50);

        Suspend(false);
        duel.Run(0.5, rate);
        Assert.Equal(ReferenceHeight(), duel.Fighters.StateOf(Rival).Position.Y, 1f);

        void Suspend(bool isSuspended)
        {
            duel.Fighters.SetSuspended(Player, isSuspended);
            duel.Fighters.SetSuspended(Rival, isSuspended);
        }
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_rush_follows_a_strike_and_lands_all_its_blows(int rate)
    {
        using var duel = new Duel(60);
        duel.PlayerOrders.Next = new FighterOrders { Attack = FighterAction.Strike };
        duel.Run(0.3, rate);
        duel.PlayerOrders.Next = new FighterOrders { Attack = FighterAction.RushForward };
        duel.Run(6, rate);
        Assert.Equal(1 + MeleeValues.Settings.Rush.Blows, duel.Events.OfType<HitLanded>().Count());
    }

    private static float ReferenceHeight()
    {
        using var duel = new Duel(100);
        duel.PlayerOrders.Next = new FighterOrders { Attack = FighterAction.LaunchUp };
        duel.Run(1.2, 60);
        return duel.Fighters.StateOf(Rival).Position.Y;
    }
}
