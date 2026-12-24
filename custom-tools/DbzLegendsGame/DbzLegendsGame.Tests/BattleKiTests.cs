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

/// <summary>The ki in a battle between two teams of three, with the rules of the blows and the physics of the engine.</summary>
public sealed class BattleKiTests
{
    // The first fighters face each other in the middle; their teammates are behind them, in the line of fire.
    private static readonly Vector3[] Places = [new(100, 0, 0), new(200, 0, 0), new(300, 0, 200), new(-100, 0, 0), new(-200, 0, 0), new(-300, 0, -200)];

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_volley_goes_from_the_button_to_the_gauge(int rate)
    {
        using var arena = new Arena();
        arena.Shoot(0, 1, rate);

        // Half of the charge of 40 steps, or almost.
        ShotsRequested request = Assert.Single(arena.Of<ShotsRequested>());
        Assert.InRange(request.Shots, 9, 10);
        Assert.Equal(16000 - 200 * request.Shots, arena.Fighters.StateOf(0).Ki, 1f);
        HitLanded[] hits = [.. arena.Of<HitLanded>()];
        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Equal((0, 3, FighterAction.Shoot), (hit.Attacker, hit.Target, hit.Attack)));
        Assert.Equal(hits.Length, arena.Of<GaugeContributed>().Count());
        Assert.All(arena.Of<GaugeContributed>(), gauge => Assert.Equal((0, 133.2f), (gauge.Fighter, gauge.Amount)));
        Assert.Equal(1600, arena.Fighters.StateOf(3).Health);
        Assert.Equal(0, arena.Ki.BlastCount);
    }

    [Fact]
    public void An_aura_turns_the_blasts_away()
    {
        using var arena = new Arena();
        arena.Fighters.EnergyOf(3).SetAura(true);
        arena.Shoot(0, 1, 60);

        Assert.NotEmpty(arena.Of<ShotsRequested>());
        Assert.DoesNotContain(arena.Of<HitLanded>(), hit => hit.Target == 3);
    }

    [Fact]
    public void What_follows_a_fighter_is_drawn_where_it_goes()
    {
        using var arena = new Arena();
        arena.Run(0.1, 60);
        Assert.Equal(["aura-motion", "aura-trail", "aura-upright", "charge-flame", "hand-glow", "ki-blast"],
            arena.Moving.Select(entity => entity.Name).Distinct().Order(StringComparer.Ordinal));
        Assert.All(arena.Moving, entity => Assert.True(entity.GetResolvedPolicies().UsesDynamicSpatialMaintenance, entity.Name));

        // Far from where everything entered the world. The sprites without a picture did not enter this one.
        Entity[] followers = [.. arena.World.World.Entities.Where(entity => entity.Name == "aura-motion" || entity.Name == "afterimage")];
        Assert.Equal(2, followers.Select(entity => entity.Name).Distinct().Count());
        var place = new Vector3(5000, 0, 5000);
        foreach (Entity entity in followers)
            entity.RootComponent.LocalPosition = place;
        arena.World.World.Update(1f / 60);

        var found = new List<Entity>();
        arena.World.World.SpatialServices.WorldIndex.Query(new BoundingBox(place - new Vector3(500), place + new Vector3(500)), found);
        Assert.All(followers, entity => Assert.Contains(entity, found));
    }

    [Fact]
    public void Nobody_shoots_its_own_team()
    {
        using var arena = new Arena();
        // The second fighter has the first one between it and its opponent.
        arena.Shoot(1, 1, 60);

        HitLanded[] hits = [.. arena.Of<HitLanded>()];
        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Equal((1, 1), (hit.Attacker, BattleSeats.TeamOf(hit.Target))));
    }

    [Fact]
    public void The_blasts_follow_the_target_the_fighter_has_now()
    {
        using var arena = new Arena();
        arena.Fighters.SetTarget(0, 5);
        arena.Shoot(0, 1, 60);

        Assert.NotEmpty(arena.Of<HitLanded>());
        Assert.All(arena.Of<HitLanded>(), hit => Assert.Equal(5, hit.Target));
    }

    [Theory]
    [InlineData(FighterAction.Strike, false, "hit")]
    [InlineData(FighterAction.Strike, true, "guarded")]
    [InlineData(FighterAction.Shoot, false, "impact")]
    [InlineData(FighterAction.Shoot, true, "guarded")]
    [InlineData(FighterAction.RushForward, false, "combo")]
    [InlineData(FighterAction.RushClockwise, false, "combo")]
    [InlineData(FighterAction.RushCounterclockwise, false, "combo")]
    [InlineData(FighterAction.LaunchUp, false, "heavy-right")]
    [InlineData(FighterAction.LaunchDown, false, "heavy-right")]
    [InlineData(FighterAction.LaunchForward, false, "heavy-right")]
    [InlineData(FighterAction.LaunchForward, true, "guarded")]
    public void Each_blow_has_its_sparks(FighterAction attack, bool isGuarded, string expected)
    {
        using var arena = new Arena();
        Vector3 place = Places[3] + new Vector3(0, 40, 0);
        arena.Events.Publish(isGuarded
            ? new HitGuarded(0, 0, 3, attack, place)
            : new HitLanded(0, 0, 3, attack, FighterReaction.Stagger, place, 0));
        arena.Run(1 / 60.0, 60);

        Assert.Equal([expected], arena.Effects);
    }

    [Fact]
    public void A_scene_starts_with_nothing_of_the_fight()
    {
        using var arena = new Arena();
        arena.Fighters.EnergyOf(4).SetAura(true);
        arena.Orders[0].Held = new FighterOrders { Shoot = true };
        arena.Run(1, 60);
        arena.Orders[0].Held = default;
        arena.Run(0.2, 60);
        arena.Ki.Effects.AttackSmoke(Vector3.Zero);
        Assert.True(arena.Ki.BlastCount > 0);
        Assert.Contains("aura-upright", arena.Shown);

        // More than the gauge holds: the next update starts the super attack.
        arena.Events.Publish(new GaugeContributed(arena.Fighters.Time, 0, 1e6f));
        arena.Run(0.1, 60);

        Assert.Equal(BattlePhase.SuperAttack, arena.Flow.Phase);
        Assert.Equal((0, 0), (arena.Ki.BlastCount, arena.Ki.Effects.Count));
        Assert.Empty(arena.Shown);
    }

    [Fact]
    public void The_end_of_the_battle_takes_everything_out_of_the_world()
    {
        var arena = new Arena();
        arena.Shoot(0, 0.5, 60);
        arena.Ki.Dispose();
        arena.World.Run(0.1, 60);

        Assert.Equal(6, arena.World.World.Entities.Count(entity => !entity.ToBeRemoved));
        arena.Dispose();
    }

    private sealed class Orders : IFighterOrderSource
    {
        public FighterOrders Held { get; set; }

        public FighterOrders Read(in FighterView view, float seconds) => Held;
    }

    private sealed class Arena : IGameplayEventListener, IDisposable
    {
        private readonly EffectWorld _effects = new();
        private readonly BattleSpace _space = new();
        private readonly BattleSteps _steps;
        private readonly List<IGameplayEvent> _events = [];

        public Arena()
        {
            Flow = new BattleFlow(BattleValues.Battle(), BattleValues.Rules);
            Events.Register(this);
            Fighters = new BattleFighters(FlightValues.Settings, MeleeValues.Settings, _space, Events, new Random(1));
            // Guid.Empty: nothing to load.
            var assets = new KiAttackAssets
            {
                Blast = Guid.Empty, ChargeFlameStart = Guid.Empty, ChargeFlame = Guid.Empty, HandGlow = Guid.Empty,
                AuraMotionModel = Guid.Empty, AuraTrailModel = Guid.Empty, AuraUprightModel = Guid.Empty, AuraMaterials = [Guid.Empty],
                Effects = _effects.Assets,
            };
            var table = new FighterKiAttackTable { Fighters = [.. new[] { 1, 2, 3, 11, 12, 13 }.Select(number => KiAttackValues.First with { Number = number })] };
            Ki = new BattleKi(World.World, Flow, Fighters, Events, new BattleKiDocuments(assets, KiAttackValues.Settings, table), () => Vector3.UnitX, new Random(2));
            for (int seat = 0; seat < BattleSeats.Count; seat++)
                Add(seat);
            _steps = new BattleSteps(World.World, seconds =>
            {
                Ki.UpdateBlasts(seconds);
                for (int seat = 0; seat < BattleSeats.Count; seat++)
                    Fighters.SetSuspended(seat, Flow.AreFightersSuspended);
                Fighters.Update(seconds);
                Flow.Update(seconds, Fighters.Time);
                Ki.UpdateViews(seconds);
            }, Ki.Show);
            Ki.SmoothWith(entity =>
            {
                Moving.Add(entity);
                _steps.Smooth(entity);
            });
            Flow.Start();
            Flow.Update(BattleValues.Rules.EnteringSeconds, 0);
        }

        public HeadlessWorld World => _effects.Headless;
        public BattleFlow Flow { get; }
        public BattleFighters Fighters { get; }
        public BattleKi Ki { get; }
        public GameplayEventBus Events { get; } = new();
        public Dictionary<int, Orders> Orders { get; } = [];

        public List<string> Effects => _effects.Playing();

        /// <summary>What the battle moves and has drawn between two steps.</summary>
        public List<Entity> Moving { get; } = [];

        /// <summary>What is seen, without the fighters.</summary>
        public List<string> Shown => [.. World.World.Entities.Where(entity => entity.IsVisible && !entity.ToBeRemoved && !entity.Name.StartsWith("fighter-seat", StringComparison.Ordinal)).Select(entity => entity.Name)];

        public IEnumerable<T> Of<T>() => _events.OfType<T>();

        public void Run(double seconds, int rate) => World.Run(seconds, rate);

        /// <summary>Holds the button for a time, then waits for the end of the blasts.</summary>
        public void Shoot(int seat, double seconds, int rate)
        {
            Orders[seat].Held = new FighterOrders { Shoot = true };
            Run(seconds, rate);
            Orders[seat].Held = default;
            Run(4, rate);
        }

        public void OnGameplayEvent(IGameplayEvent gameplayEvent)
        {
            _events.Add(gameplayEvent);
            if (gameplayEvent is IBattleEvent battleEvent)
                Flow.Receive(battleEvent);
        }

        public void Dispose()
        {
            _steps.Dispose();
            Ki.Dispose();
            _effects.Dispose();
        }

        private void Add(int seat)
        {
            var root = new TransformComponent { LocalPosition = Places[seat] };
            var volume = new CollisionComponent();
            volume.PhysicsDefinition.PhysicsType = PhysicsType.Kinetic;
            volume.PhysicsDefinition.ProfileName = BattleCollision.FighterProfile;
            volume.Fixtures.Add(new ColliderFixture(new Box { Size = new Vector3(BattleCollision.FighterSize) }));
            root.AddChildComponent(volume);
            var sprite = new AnimatedSpriteComponent();
            root.AddChildComponent(sprite);
            var entity = new Entity { Name = $"fighter-seat-{seat}", RootComponent = root };
            var controller = new CharacterControllerComponent();
            controller.Settings.ProfileName = BattleCollision.FighterProfile;
            entity.AddComponent(controller);
            World.Add(entity);
            var body = new FighterBody(entity);
            _space.Add(seat, body);
            int side = BattleSeats.TeamOf(seat);
            Fighters.Add(seat, new FighterSetup
            {
                Flight = FlightValues.First, Melee = MeleeValues.First, Body = body, Orders = Orders[seat] = new Orders(),
                Target = side == 0 ? seat + 3 : seat - 3, Health = 1600, Facing = side == 0 ? -Vector3.UnitX : Vector3.UnitX,
                Volley = Ki.Add(seat, body, sprite, Flow.Roster.CharacterOf(seat)),
            });
        }
    }
}
