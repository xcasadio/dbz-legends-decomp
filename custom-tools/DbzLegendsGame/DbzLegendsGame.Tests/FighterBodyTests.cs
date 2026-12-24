using CasaEngine.Engine.Physics;
using CasaEngine.Engine.Geometry;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The flight with the character controller of the engine, in an arena with its six limits.</summary>
public sealed class FighterBodyTests
{
    private const float Half = BattleCollision.FighterSize / 2;

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    /// <summary>Gives the same orders at each step; the presses count for the first one only.</summary>
    private sealed class Orders(FlightOrders first, FlightOrders held) : IFighterOrderSource
    {
        private bool _isStarted;

        public FighterOrders Read(in FighterView view, float seconds)
        {
            FlightOrders orders = _isStarted ? held : first;
            _isStarted = true;
            return new FighterOrders { Flight = orders };
        }
    }

    private sealed class Duel : IDisposable
    {
        private readonly HeadlessWorld _world = new();
        private readonly BattleSteps _steps;
        private (Vector3 Place, float Speed)? _goal;

        public Duel(Vector3 place, Vector3 opponent, bool aura = false)
        {
            // The inner face of each limit is half a body behind the last place of a fighter.
            Wall(new Vector3(-480 - Half - 50, 384, 0), new Vector3(100, 1200, 1300));
            Wall(new Vector3(480 + Half + 50, 384, 0), new Vector3(100, 1200, 1300));
            Wall(new Vector3(0, 384, -480 - Half - 50), new Vector3(1300, 1200, 100));
            Wall(new Vector3(0, 384, 480 + Half + 50), new Vector3(1300, 1200, 100));
            Wall(new Vector3(0, -Half - 50, 0), new Vector3(1300, 100, 1300));
            Wall(new Vector3(0, 768 + Half + 50, 0), new Vector3(1300, 100, 1300));

            Player = Fighter(0, place, opponent);
            Opponent = Fighter(3, opponent, place);
            Player.Flight.Energy.SetAura(aura);
            _steps = new BattleSteps(_world.World, Step);
        }

        public FlyingFighter Player { get; }
        public FlyingFighter Opponent { get; }
        public Vector3 Place => Player.Body.Position;

        public void Hold(FlightOrders orders, double seconds, int rate, Action? eachFrame = null)
            => Give(orders, orders with { ForwardPressed = false, BackPressed = false, PowerPressed = false, Dash = null }, seconds, rate, eachFrame);

        public void Give(FlightOrders first, FlightOrders held, double seconds, int rate, Action? eachFrame = null)
        {
            Player.Orders = new Orders(first, held);
            _world.Run(seconds, rate, eachFrame);
        }

        /// <summary>Sends the body straight to a place, without the rules of the flight.</summary>
        public void GoTo(Vector3 goal, float speed, double seconds)
        {
            _goal = (goal, speed);
            _world.Run(seconds, 60);
            _goal = null;
        }

        public void Dispose()
        {
            _steps.Dispose();
            _world.Dispose();
        }

        private void Step(float seconds)
        {
            if (_goal is not { } goal)
            {
                FlyingFighter.UpdateDuel(Player, Opponent, seconds);
                return;
            }

            Vector3 way = goal.Place - Place;
            float distance = way.Length();
            Player.Body.Move(distance < 1 ? FlightMotion.Stop : new FlightMotion(way / distance, Math.Min(goal.Speed, distance / seconds), null), seconds);
        }

        private FlyingFighter Fighter(int seat, Vector3 place, Vector3 opponent)
        {
            var root = new TransformComponent { LocalPosition = place };
            var volume = new CollisionComponent();
            volume.PhysicsDefinition.PhysicsType = PhysicsType.Kinetic;
            volume.PhysicsDefinition.ProfileName = BattleCollision.FighterProfile;
            volume.Fixtures.Add(new ColliderFixture(new Box { Size = new Vector3(BattleCollision.FighterSize) }));
            root.AddChildComponent(volume);
            var entity = new Entity { Name = $"fighter-{seat}", RootComponent = root };
            var controller = new CharacterControllerComponent();
            BattleCollision.Fit(controller.Settings);
            entity.AddComponent(controller);
            _world.Add(entity);
            return new FlyingFighter(seat, new FighterFlight(FlightValues.Settings, FlightValues.First, opponent - place), new FighterBody(entity), 1600);
        }

        private void Wall(Vector3 place, Vector3 size)
        {
            var volume = new CollisionComponent { LocalPosition = place };
            volume.Fixtures.Add(new ColliderFixture(new Box { Size = size }));
            _world.Add(new Entity { Name = "limit", RootComponent = volume });
        }
    }

    private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance)
        => Assert.True(Vector3.Distance(expected, actual) <= tolerance, $"expected {expected}, got {actual}");

    [Fact]
    public void A_fighter_always_leaves_a_corner_of_the_arena()
    {
        var random = new Random(1);
        using var duel = new Duel(new(-400, 700, 400), new(0, 0, 0));
        for (int i = 0; i < 1500; i++)
        {
            // Pushed into the wall and the ceiling, then back to the ground.
            duel.Player.Body.Teleport(new(-400 - random.Next(80), 700 + random.Next(60), 300 + random.NextSingle() * 150));
            duel.GoTo(new(-900 + random.Next(300), 900 + random.Next(500), random.Next(500)), 300 + random.Next(1700), 0.6);
            Vector3 corner = duel.Place;
            duel.GoTo(new(-480, 0, corner.Z - 25 + random.Next(3) * 5), 1994.2f, 0.1);
            Assert.True(Vector3.Distance(corner, duel.Place) > 50, $"stuck at {corner} after {i} tries");
        }
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Forward_crosses_the_arena_and_stops_in_front_of_the_opponent(int rate)
    {
        using var duel = new Duel(new(-400, 0, 0), new(400, 0, 0));
        var forward = new FlightOrders { Forward = true, ForwardPressed = true };
        duel.Hold(forward, 0.5, rate);
        // 295 units in half a second, for an acceleration of 0.20 s.
        Assert.Equal(295, duel.Place.X + 400, 295 * 0.05);
        duel.Hold(forward, 0.8, rate);
        AssertNear(new(375, 0, 0), duel.Place, 0.5f);
        AssertNear(new(400, 0, 0), duel.Opponent.Body.Position, 0.01f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Forward_goes_down_in_a_straight_line(int rate)
    {
        using var duel = new Duel(new(-400, 600, -300), new(300, 0, 300));
        Vector3 start = duel.Place, end = new(300 - 25 * 0.7593f, 0, 300 - 25 * 0.6508f);
        duel.Hold(new() { Forward = true }, 2, rate, () =>
        {
            Vector3 way = Vector3.Normalize(end - start), done = duel.Place - start;
            Assert.InRange((done - way * Vector3.Dot(done, way)).Length(), 0, 2);
        });
        AssertNear(end, duel.Place, 1);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Back_with_the_aura_ends_exactly_at_the_limit_and_keeps_its_height(int rate)
    {
        using var duel = new Duel(new(-50, 300, 0), new(50, 0, 0), aura: true);
        duel.Hold(new() { Back = true, BackPressed = true }, 1.5, rate, () => Assert.InRange(duel.Place.X, -480.01f, -49));
        AssertNear(new(-480, 300, 0), duel.Place, 0.1f);
        Assert.Equal(FlightState.Idle, duel.Player.Flight.State);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_dash_up_goes_up_for_750_units(int rate)
    {
        using var duel = new Duel(new(-187, 0, 0), new(200, 0, 0), aura: true);
        duel.Hold(new() { Dash = DashSide.Up }, 1, rate);
        AssertNear(new(-187, 750, 0), duel.Place, 7.5f);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_side_dash_ends_behind_the_opponent_at_every_rate(int rate)
    {
        using var duel = new Duel(new(-60, 300, 0), new(60, 300, 0), aura: true);
        duel.Hold(new() { Dash = DashSide.Right }, 1, rate);
        Assert.Equal(377, Vector3.Distance(duel.Place, duel.Opponent.Body.Position), 3.77);
        Assert.InRange(duel.Place.X, 60, 480);
        Assert.Equal(300, duel.Place.Y, 0.1);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_limit_ends_a_dash_early(int rate)
    {
        using var duel = new Duel(new(-400, 700, 0), new(0, 700, 0), aura: true);
        duel.Hold(new() { Dash = DashSide.Up }, 0.3, rate);
        Assert.Equal(768, duel.Place.Y, 0.1);
        Assert.Equal(FlightState.Idle, duel.Player.Flight.State);
    }

    [Fact]
    public void A_fighter_slides_along_a_limit()
    {
        // It goes back at an angle to the limit, so only a part of the movement is lost.
        using var duel = new Duel(new(-400, 300, 0), new(-200, 0, -200));
        duel.Hold(new() { Back = true, BackPressed = true }, 0.6, 60);
        Assert.Equal(-480, duel.Place.X, 0.1);
        Assert.InRange(duel.Place.Z, 150, 480);
        Assert.Equal(FlightState.Back, duel.Player.Flight.State);
    }

    [Fact]
    public void Two_fighters_do_not_stop_each_other()
    {
        // The dash away starts inside the volume of the opponent.
        using var duel = new Duel(new(0, 300, 0), new(25, 300, 0), aura: true);
        duel.Hold(new() { Dash = DashSide.Back }, 0.2, 60);
        Assert.InRange(duel.Place.X, -200, -100);
    }

    [Fact]
    public void A_fighter_looks_at_its_opponent()
    {
        using var duel = new Duel(new(100, 0, 0), new(-100, 0, 100));
        duel.Hold(default, 0.1, 60);
        SceneComponent root = duel.Player.Body.Root;
        AssertNear(Vector3.Normalize(new(-200, 0, 100)), root.Forward, 1e-3f);
    }

    [Fact]
    public void The_status_says_what_the_fighter_does()
    {
        using var duel = new Duel(new(-400, 0, 0), new(400, 0, 0));
        duel.Hold(new() { Forward = true, ForwardPressed = true }, 0.1, 60);
        FighterSnapshot forward = duel.Player.Snapshot(3);
        Assert.Equal((FighterAction.Forward, FighterCondition.Able, 1), (forward.Status.Action, forward.Status.Condition, forward.Status.Changes));
        duel.Player.Flight.Energy.SetKi(399);
        duel.Hold(default, 0.1, 60);
        Assert.Equal((FighterAction.Stay, FighterCondition.Exhausted), (duel.Player.Snapshot(3).Status.Action, duel.Player.Snapshot(3).Status.Condition));
    }
}
