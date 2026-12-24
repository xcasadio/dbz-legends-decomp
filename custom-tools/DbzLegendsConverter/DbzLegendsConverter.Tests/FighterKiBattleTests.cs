using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Tests;
using Microsoft.Xna.Framework;
using PsxFormats.Tests;
using Xunit;

namespace DbzLegendsConverter.Tests;

using FighterView = DbzLegendsGame.Battle.Contracts.FighterView;

/// <summary>Each fighter of the game strikes, loads its ki, lights its aura and shoots, with the values of VS.EXE, at the frame
/// rates the game must stand.</summary>
public sealed class FighterKiBattleTests
{
    private const int Shooter = 0, Rival = 3;

    private static readonly Lazy<Tables> Game = new(Tables.Read);

    public static TheoryData<int> Numbers => new(Enumerable.Range(1, BattleConfiguration.CharacterCount));

    [Theory]
    [MemberData(nameof(Numbers))]
    public void Every_fighter_strikes_charges_lights_its_aura_and_shoots(int number)
    {
        FighterKiAttackStats stats = Game.Value.Ki.Of(number);
        Assert.InRange(stats.AuraColor, 0, 9);
        foreach (int rate in new[] { 30, 60, 144 })
        {
            using var battle = new Battle(number, rate);
            FighterEnergy energy = battle.Fighters.EnergyOf(Shooter);

            battle.Orders.Next = new FighterOrders { Attack = FighterAction.Strike };
            battle.Run(2);
            HitLanded strike = Assert.Single(battle.Of<HitLanded>());
            Assert.Equal((Shooter, Rival, FighterAction.Strike), (strike.Attacker, strike.Target, strike.Attack));

            energy.SetKi(4000);
            battle.Orders.Held = new FighterOrders { Flight = new FlightOrders { Power = true } };
            battle.Run(1);
            Assert.Equal(FighterAction.Charge, battle.Fighters.StateOf(Shooter).Status.Action);
            Assert.Equal(4000 + Game.Value.Flight.ChargeKiPerSecond, energy.Ki, Game.Value.Flight.ChargeKiPerSecond / 20);
            Assert.Equal(["charge-flame"], battle.Followers());

            battle.Orders.Held = default;
            battle.Orders.Next = new FighterOrders { Aura = true };
            battle.Run(1);
            Assert.True(battle.Fighters.StateOf(Shooter).HasAura);
            Entity aura = Assert.Single(battle.Shown("aura-upright"));
            Assert.Equal(battle.Fighters.StateOf(Shooter).Position + new Vector3(0, stats.UprightAura.Height, 0), aura.RootComponent.LocalPosition);
            battle.Orders.Next = new FighterOrders { Aura = false };
            battle.Run(1);
            Assert.Empty(battle.Followers());

            energy.SetKi(Game.Value.Flight.MaximumKi);
            battle.Place(Shooter, new Vector3(-100, 0, 0));
            battle.Place(Rival, new Vector3(100, 0, 0));
            battle.Orders.Held = new FighterOrders { Shoot = true };
            battle.Run(2.2);
            Assert.Equal(["hand-glow"], battle.Followers());
            Assert.Equal(new Vector3(-100 + stats.LevelHand.Forward, stats.LevelHand.Height, 0), battle.Shown("hand-glow").Single().RootComponent.LocalPosition);
            battle.Orders.Held = default;
            battle.Run(4);
            Assert.Equal(stats.Shots, Assert.Single(battle.Of<ShotsRequested>()).Shots);
            Assert.Contains(battle.Of<HitLanded>(), hit => hit is { Attacker: Shooter, Target: Rival, Attack: FighterAction.Shoot });
            Assert.Equal(0, battle.Ki.BlastCount);
        }
    }

    private sealed record Tables(BattleFlightSettings Flight, FighterFlightTable Flights, BattleMeleeSettings Melee, FighterMeleeTable Melees,
        BattleRules Rules, KiAttackSettings KiSettings, FighterKiAttackTable Ki)
    {
        public static Tables Read()
        {
            ConverterInputs inputs = ConverterInputs.Open(Path.GetDirectoryName(GameData.File(ConverterInputs.VsExe))!);
            VsExeConstants constants = VsExeConstants.Read(inputs.VsExePath);
            BattleFlightConstants flight = BattleFlightConstants.Read(inputs.VsExePath);
            BattleMeleeSource melee = BattleMeleeSource.Read(inputs.VsExePath, constants.FramesPerSecond);
            KiAttackSource ki = KiAttackSource.Read(inputs, constants);
            return new Tables(BattleFlightDataWriter.Settings(flight, constants.FramesPerSecond), BattleFlightDataWriter.Fighters(flight, constants),
                melee.Settings, melee.Fighters,
                BattleRulesDataWriter.Rules(BattleRulesConstants.Read(inputs.VsExePath), flight, constants.FramesPerSecond),
                KiAttackDataWriter.Settings(ki.Constants, constants.FramesPerSecond, 0), KiAttackDataWriter.Fighters(ki));
        }
    }

    private sealed class Script : IFighterOrderSource
    {
        public FighterOrders? Next { get; set; }
        public FighterOrders Held { get; set; }

        public FighterOrders Read(in FighterView view, float seconds)
        {
            FighterOrders orders = Next ?? Held;
            Next = null;
            return orders;
        }
    }

    /// <summary>One fighter against another one that does nothing, without a picture.</summary>
    private sealed class Battle : IGameplayEventListener, IDisposable
    {
        private readonly EffectWorld _world = new();
        private readonly BattleSpace _space = new();
        private readonly Dictionary<int, ArenaBody> _bodies = [];
        private readonly List<IGameplayEvent> _events = [];
        private readonly List<Entity> _followers = [];
        private readonly BattleFlow _flow;
        private readonly int _rate;

        public Battle(int number, int rate)
        {
            _rate = rate;
            int rival = number % BattleConfiguration.CharacterCount + 1;
            Tables game = Game.Value;
            var bus = new GameplayEventBus();
            bus.Register(this);
            _flow = new BattleFlow(BattleConfiguration.Create(new BattleTeam(BattleController.Ai, [number]), new BattleTeam(BattleController.Ai, [rival]), 1,
                BattleDifficulty.Normal), game.Rules);
            Fighters = new BattleFighters(game.Flight, game.Melee, _space, bus, new Random(1));
            // Guid.Empty: nothing to load.
            var assets = new KiAttackAssets
            {
                Blast = Guid.Empty, ChargeFlameStart = Guid.Empty, ChargeFlame = Guid.Empty, HandGlow = Guid.Empty,
                AuraMotionModel = Guid.Empty, AuraTrailModel = Guid.Empty, AuraUprightModel = Guid.Empty, AuraMaterials = new Guid[10],
                Effects = _world.Assets,
            };
            Ki = new BattleKi(_world.Headless.World, _flow, Fighters, bus, new BattleKiDocuments(assets, game.KiSettings, game.Ki), () => Vector3.UnitX, new Random(2));
            Add(Shooter, number, new Vector3(-20, 0, 0), Rival, Orders);
            Add(Rival, rival, new Vector3(20, 0, 0), Shooter, IdleOrderSource.Instance);
            Ki.SmoothWith(_followers.Add);
        }

        public Script Orders { get; } = new();
        public BattleFighters Fighters { get; }
        public BattleKi Ki { get; }

        public IEnumerable<T> Of<T>() => _events.OfType<T>();

        /// <summary>What surrounds the fighters and is seen.</summary>
        public string[] Followers() => [.. _followers.Where(entity => entity.IsVisible).Select(entity => entity.Name)];

        public Entity[] Shown(string name) => [.. _followers.Where(entity => entity.IsVisible && entity.Name == name)];

        public void Place(int seat, Vector3 position) => _bodies[seat].Teleport(position);

        public void Run(double seconds)
        {
            float step = 1f / _rate;
            for (int i = (int)Math.Round(seconds * _rate); i > 0; i--)
            {
                Ki.UpdateBlasts(step);
                Fighters.Update(step);
                Ki.UpdateViews(step);
                Ki.Show();
                _world.Headless.World.Update(step);
            }
        }

        public void OnGameplayEvent(IGameplayEvent gameplayEvent) => _events.Add(gameplayEvent);

        public void Dispose()
        {
            Ki.Dispose();
            _world.Dispose();
        }

        private void Add(int seat, int number, Vector3 place, int target, IFighterOrderSource orders)
        {
            Tables game = Game.Value;
            ArenaBody body = _bodies[seat] = new ArenaBody(place);
            _space.Add(seat, body);
            Fighters.Add(seat, new FighterSetup
            {
                Flight = game.Flights.Of(number), Melee = game.Melees.Of(number), Body = body, Orders = orders, Target = target,
                Health = game.Rules.MaximumHealth, Facing = seat == Shooter ? Vector3.UnitX : -Vector3.UnitX,
                Volley = Ki.Add(seat, body, new AnimatedSpriteComponent(), number),
            });
        }
    }
}
