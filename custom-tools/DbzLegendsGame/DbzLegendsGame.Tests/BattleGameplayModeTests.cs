using CasaEngine.Engine.Geometry;
using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Scene.Cameras;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The mode of a battle in a world of the engine, with its characters, its camera and simulated players.</summary>
public sealed class BattleGameplayModeTests
{
    public static TheoryData<int> Rates => new(FlightValues.Rates);

    [Fact]
    public void The_fighters_wait_at_their_places_until_START()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.Run(2);
        Assert.Equal(BattlePhase.Opening, battle.Mode.Flow.Phase);
        for (int seat = 0; seat < BattleSeats.Count; seat++)
        {
            FighterSnapshot fighter = battle.Mode.Fighters.StateOf(seat);
            Assert.Equal(battle.StartOf(seat), fighter.Position);
            Assert.Equal((seat + 3) % 6, fighter.Target);
            Assert.Equal(BattleValues.Rules.MaximumHealth, fighter.Health);
        }

        battle.Press(0, BattleActions.Start);
        Assert.Equal(BattlePhase.Entering, battle.Mode.Flow.Phase);
        battle.Run(BattleValues.Rules.EnteringSeconds + 0.1);
        Assert.Equal(BattlePhase.Fighting, battle.Mode.Flow.Phase);
    }

    [Fact]
    public void Each_player_changes_its_fighter_and_its_target()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.StartFight();
        BattleRoster roster = battle.Mode.Flow.Roster;

        battle.Press(0, BattleActions.LeftTeamNext);
        Assert.Equal((1, 3), (roster.ActiveOf(BattleSide.Team1), roster.ActiveOf(BattleSide.Team2)));
        // The buttons are the same for both players: those of the right choose in the team of the right (0x80057064).
        battle.Press(1, BattleActions.RightTeamNext);
        Assert.Equal((1, 4), (roster.ActiveOf(BattleSide.Team1), roster.ActiveOf(BattleSide.Team2)));
        int before = roster.TargetOf(1);
        battle.Press(0, BattleActions.RightTeamNext);
        Assert.NotEqual(before, roster.TargetOf(1));
        Assert.Equal((1, 4), (roster.ActiveOf(BattleSide.Team1), roster.ActiveOf(BattleSide.Team2)));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_fighters_look_at_their_targets(int rate)
    {
        using var battle = new Match(BattleValues.Battle(), rate);
        battle.Run(0.5);
        for (int seat = 0; seat < BattleSeats.Count; seat++)
            battle.AssertLooksAtTarget(seat);

        battle.StartFight();
        battle.Press(0, BattleActions.RightTeamNext);
        battle.Run(0.5);
        battle.AssertLooksAtTarget(0);
    }

    [Fact]
    public void The_camera_frames_the_active_fighters_and_their_targets()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.StartFight();
        Assert.Equal(["fighter-1", "fighter-4"], battle.Framed);
        battle.Press(0, BattleActions.LeftTeamNext);
        Assert.Equal(["fighter-1", "fighter-2", "fighter-4", "fighter-5"], battle.Framed);
    }

    [Fact]
    public void Only_the_players_that_fight_can_pause()
    {
        using var battle = new Match(BattleValues.Battle(second: BattleController.Ai));
        battle.StartFight();
        battle.Press(1, BattleActions.Start);
        Assert.False(battle.Mode.IsPaused);
        battle.Press(0, BattleActions.Start);
        Assert.True(battle.Mode.IsPaused);
        Assert.Equal(0, battle.TimeScale);

        // The screen of the pause reads the buttons, not the battle under it.
        battle.Press(0, BattleActions.Start);
        Assert.True(battle.Mode.IsPaused);
        battle.Mode.SetPaused(false);
        Assert.Equal((false, 1f), (battle.Mode.IsPaused, battle.TimeScale));
    }

    [Fact]
    public void The_press_that_ends_the_pause_does_not_start_another_one()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.StartFight();
        battle.Press(0, BattleActions.Start);

        battle.Mode.SetPaused(false);
        battle.Hold(0, BattleActions.Start, 0.5);
        Assert.False(battle.Mode.IsPaused);
        battle.Press(0, BattleActions.Start);
        Assert.True(battle.Mode.IsPaused);
    }

    [Fact]
    public void A_button_held_since_the_previous_screen_does_not_start_the_battle()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.Hold(0, BattleActions.Start, 0.5);
        Assert.Equal(BattlePhase.Opening, battle.Mode.Flow.Phase);
        battle.Press(0, BattleActions.Start);
        Assert.Equal(BattlePhase.Entering, battle.Mode.Flow.Phase);
    }

    [Fact]
    public void The_opening_and_the_entrance_cannot_be_paused()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.Mode.SetPaused(true);
        Assert.False(battle.Mode.IsPaused);
        battle.Press(0, BattleActions.Start);
        battle.Press(0, BattleActions.Start);
        Assert.False(battle.Mode.IsPaused);
    }

    [Fact]
    public void Leaving_a_paused_battle_gives_the_time_back()
    {
        using var battle = new Match(BattleValues.Battle());
        battle.StartFight();
        battle.Press(0, BattleActions.Start);
        battle.World.GameplayModeRunner.Stop();
        Assert.Equal(1, battle.TimeScale);
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void The_AI_plays_a_battle_to_its_end_and_the_result_goes_out_once(int rate)
    {
        using var battle = new Match(BattleValues.Battle(1, 1, BattleController.Ai, BattleController.Ai), rate);
        battle.StartFight();
        for (int i = 0; i < 3600 && battle.Worlds.Count == 0; i++)
            battle.Run(1);
        battle.Run(5);
        Assert.Equal([GameWorlds.BattleResult], battle.Worlds);
        Assert.NotNull(battle.Session.LastResult);
    }

    [Fact]
    public void Ten_battles_of_the_AI_end()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            using var battle = new Match(BattleValues.Battle(first: BattleController.Ai, second: BattleController.Ai), seed: seed);
            battle.StartFight();
            for (int i = 0; i < 3600 && battle.Worlds.Count == 0; i++)
                battle.Run(1);
            Assert.Equal([GameWorlds.BattleResult], battle.Worlds);
        }
    }

    /// <summary>Six fighters in an arena without a picture.</summary>
    private sealed class Match : IDisposable
    {
        private readonly EffectWorld _effects = new();
        private readonly HeadlessWorld _world;
        private readonly HashSet<string>[] _pressed = [[], []], _justPressed = [[], []];
        private readonly int _rate;
        private readonly TargetGroupCameraComponent _camera;

        public Match(BattleConfiguration configuration, int rate = 60, int seed = 5)
        {
            _rate = rate;
            _world = _effects.Headless;
            Session = new GameSession(configuration, Worlds.Add);
            AddWalls();
            foreach (BattleSide side in Enum.GetValues<BattleSide>())
            {
                for (int place = 0; place < configuration.TeamOf(side).Fighters.Count; place++)
                    AddFighter(BattleGameplayMode.FighterName((int)side * BattleSeats.TeamSize + place), BattleGameplayMode.StartPlace(BattleValues.Rules, side, place));
            }

            _camera = new TargetGroupCameraComponent();
            _camera.SetNamedTargets([new CameraGroupTargetData("fighter-1", 50), new CameraGroupTargetData("fighter-4", 50)]);
            var eye = new Entity { Name = ArenaScript.CameraName, RootComponent = new PerspectiveCameraComponent() };
            eye.AddComponent(_camera);
            _world.Add(eye);
            BattlePad[] pads = [.. _pressed.Zip(_justPressed, (pressed, justPressed) => new BattlePad(pressed.Contains, justPressed.Contains, () => Vector3.UnitX))];
            Mode = new BattleGameplayMode(Session, Documents(configuration), pads, new Random(seed));
            World.SetGameplayMode(Mode);
        }

        public GameSession Session { get; }
        public BattleGameplayMode Mode { get; }
        public List<string> Worlds { get; } = [];
        public CasaEngine.Framework.Scene.World.World World => _world.World;
        public float TimeScale => World.Game.GameManager.TimeScale;
        public IEnumerable<string> Framed => _camera.GetNamedTargets().Select(target => target.EntityName);

        public Vector3 StartOf(int seat) => BattleGameplayMode.StartPlace(BattleValues.Rules, (BattleSide)(seat / BattleSeats.TeamSize), seat % BattleSeats.TeamSize);

        /// <summary>The body of the fighter is turned to its target: the engine draws the view that goes with it.</summary>
        public void AssertLooksAtTarget(int seat)
        {
            Vector3 way = Mode.Fighters.StateOf(Mode.Flow.Roster.TargetOf(seat)).Position - Mode.Fighters.StateOf(seat).Position;
            way = Vector3.Normalize(way with { Y = 0 });
            Vector3 forward = ArenaScript.Find(World, BattleGameplayMode.FighterName(seat)).RootComponent.WorldMatrixNoScale.Forward;
            Assert.True(Vector3.Dot(forward, way) > 0.99f, $"Fighter {seat} looks along {forward} and its target is along {way}.");
        }

        public void Run(double seconds) => _world.Run(seconds, _rate);

        /// <summary>One frame with a button pressed, then one without.</summary>
        public void Press(int player, string action)
        {
            _pressed[player].Add(action);
            _justPressed[player].Add(action);
            _world.Run(1.0 / _rate, _rate);
            _pressed[player].Clear();
            _justPressed[player].Clear();
            _world.Run(1.0 / _rate, _rate);
        }

        /// <summary>A button that was already down when a screen closed: the engine gives no press (PauseInputTests).</summary>
        public void Hold(int player, string action, double seconds)
        {
            _pressed[player].Add(action);
            _world.Run(seconds, _rate);
            _pressed[player].Clear();
            _world.Run(1.0 / _rate, _rate);
        }

        public void StartFight()
        {
            Press(0, BattleActions.Start);
            Run(BattleValues.Rules.EnteringSeconds + 0.1);
        }

        public void Dispose()
        {
            World.GameplayModeRunner.Stop();
            _effects.Dispose();
        }

        private BattleDocuments Documents(BattleConfiguration configuration)
        {
            int[] characters = [.. configuration.Team1.Fighters, .. configuration.Team2.Fighters];
            return new BattleDocuments
            {
                Rules = BattleValues.Rules,
                Hud = BattleValues.Hud,
                Ki = _effects.KiDocuments(characters),
                Stage = null!,
                Flight = FlightValues.Settings,
                FighterFlights = new FighterFlightTable { Fighters = [.. characters.Select(number => FlightValues.First with { Number = number })] },
                Melee = MeleeValues.Settings,
                FighterMelees = new FighterMeleeTable { Fighters = [.. characters.Select(number => MeleeValues.First with { Number = number })] },
                Ai = FighterAiValues.Everyone,
                SuperScenes = BattleValues.SuperScenes,
            };
        }

        private void AddWalls()
        {
            // The inner faces are half a body behind the last places of a fighter.
            const float Thickness = 200, Wide = 1600;
            float side = 480 + (BattleCollision.FighterSize + Thickness) / 2, ground = -(BattleCollision.FighterSize + Thickness) / 2, ceiling = 768 - ground;
            foreach ((Vector3 place, Vector3 size) in new[]
                     {
                         (new Vector3(0, ground, 0), new Vector3(Wide, Thickness, Wide)), (new Vector3(0, ceiling, 0), new Vector3(Wide, Thickness, Wide)),
                         (new Vector3(-side, 384, 0), new Vector3(Thickness, Wide, Wide)), (new Vector3(side, 384, 0), new Vector3(Thickness, Wide, Wide)),
                         (new Vector3(0, 384, -side), new Vector3(Wide, Wide, Thickness)), (new Vector3(0, 384, side), new Vector3(Wide, Wide, Thickness)),
                     })
            {
                var wall = new CollisionComponent { LocalPosition = place };
                wall.PhysicsDefinition.PhysicsType = PhysicsType.Static;
                wall.Fixtures.Add(new ColliderFixture(new Box { Size = size }));
                _world.Add(new Entity { Name = $"wall {place}", RootComponent = wall });
            }
        }

        private void AddFighter(string name, Vector3 place)
        {
            var root = new TransformComponent { LocalPosition = place };
            var volume = new CollisionComponent();
            volume.PhysicsDefinition.PhysicsType = PhysicsType.Kinetic;
            volume.PhysicsDefinition.ProfileName = BattleCollision.FighterProfile;
            volume.Fixtures.Add(new ColliderFixture(new Box { Size = new Vector3(BattleCollision.FighterSize) }));
            root.AddChildComponent(volume);
            root.AddChildComponent(Sprite());
            var entity = new Entity { Name = name, RootComponent = root };
            var controller = new CharacterControllerComponent();
            BattleCollision.Fit(controller.Settings);
            entity.AddComponent(controller);
            _world.Add(entity, new Entity { Name = name + BattleGameplayMode.ShadowSuffix, RootComponent = new TransformComponent { LocalPosition = place } });
        }

        // Every animation of a fighter, without a picture.
        private static AnimatedSpriteComponent Sprite()
        {
            var sprite = new AnimatedSpriteComponent();
            foreach (string end in new[] { typeof(FighterAnimator), typeof(FighterMeleeAnimationNames) }
                         .SelectMany(names => names.GetFields().Where(field => field.IsLiteral).Select(field => (string)field.GetRawConstantValue()!)))
            {
                var data = new DirectionalAnimation2dData { Name = "gkn-" + end };
                var animation = new Animation2dData { Name = end };
                data.Directions.Add(new DirectionalAnimation2dDirection { AnimationId = animation.Id });
                sprite.AddDirectionalAnimation(new DirectionalAnimation2d(data, [animation]));
            }

            return sprite;
        }
    }
}
