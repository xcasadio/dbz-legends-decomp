using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>When the fighters make their effects, the same at every rate.</summary>
public sealed class FighterEffectsTests
{
    private const int Player = MeleeArena.Player, Rival = MeleeArena.Rival;
    private const float Step = (float)FlightValues.Step;

    public static TheoryData<int> Rates => new(FlightValues.Rates);

    /// <summary>Two fighters, their effects, and sprites whose events a test sends by playing an animation.</summary>
    private sealed class Stage : IDisposable
    {
        private readonly FighterEffects _effects;
        private readonly HeadlessWorld _world = new();
        private readonly Dictionary<int, AnimatedSpriteComponent> _sprites = [];
        private readonly float _seconds;

        public Stage(int rate, float distance, float height = 0, float rivalHeight = 0)
        {
            _seconds = 1f / rate;
            Arena = new MeleeArena(rate, distance, height, rivalHeight);
            _effects = new FighterEffects(Arena.Fighters, MeleeValues.Settings.Dust, Arena.Bus, Shown.Add);
            foreach (int seat in new[] { Player, Rival })
            {
                var sprite = new AnimatedSpriteComponent();
                _world.Add(new Entity { Name = $"fighter-{seat}", RootComponent = sprite });
                _sprites.Add(seat, sprite);
                _effects.Add(seat, sprite);
            }
        }

        public MeleeArena Arena { get; }
        public List<FighterEffect> Shown { get; } = [];

        public int Count(FighterEffectKind kind) => Shown.Count(effect => effect.Kind == kind);

        public bool LeavesImages(int seat) => _effects.LeavesImages(seat);

        public void Update()
        {
            Arena.Update();
            _effects.Update(_seconds);
        }

        public void RunUntil(Func<bool> isDone)
        {
            for (int i = 0; !isDone(); i++)
            {
                Assert.True(i * _seconds < 10, "It did not happen.");
                Update();
            }
        }

        /// <summary>Plays an animation with one event.</summary>
        public void Send(int seat, string name)
        {
            var data = new Animation2dData { Name = name, AnimationType = AnimationType.Once };
            data.Parts.Add(new Animation2dPartData { Id = "body" });
            var track = new Animation2dTrackData { TargetPartId = "body", Property = Animation2dTrackProperty.Position };
            track.PositionKeyframes.Add(new Animation2dVector2KeyframeData(1, Vector2.Zero));
            data.Tracks.Add(track);
            data.Events.Add(new AnimationEventAsset(0.05f, name));
            var animation = new Animation2d(data);
            _sprites[seat].AddAnimation(animation);
            _sprites[seat].SetCurrentAnimation(animation, true);
            _world.Run(0.2, 60);
        }

        public void Dispose()
        {
            _effects.Dispose();
            _world.Dispose();
        }
    }

    private static FighterOrders Fly(bool forward = false, bool back = false) => new() { Flight = new FlightOrders { Forward = forward, Back = back } };

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_rush_on_the_ground_makes_smoke_at_each_blow_except_the_clockwise_one(int rate)
    {
        foreach ((FighterAction rush, float height, bool hasSmoke) in new[]
                 {
                     (FighterAction.RushForward, 0f, true), (FighterAction.RushForward, 300f, false), (FighterAction.RushClockwise, 0f, false),
                 })
        {
            using var stage = new Stage(rate, 60, height, height);
            stage.Arena.Attack(Player, FighterAction.Strike);
            stage.RunUntil(() => stage.Arena.Of<HitLanded>().Any());
            stage.Update();
            stage.Arena.Attack(Player, rush);
            stage.RunUntil(() => stage.Arena.Of<AttackEnded>().Any(ended => ended.Attack == rush));
            int blows = stage.Arena.Of<HitLanded>().Count(hit => hit.Attack == rush);
            Assert.Equal(MeleeValues.Settings.Rush.Blows, blows);
            Assert.Equal(hasSmoke ? blows : 0, stage.Count(FighterEffectKind.AttackSmoke));
        }
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_chase_raises_dust_on_the_ground_for_half_of_its_time_and_leaves_images(int rate)
    {
        using var stage = new Stage(rate, 100);
        stage.Arena.Attack(Player, FighterAction.LaunchForward);
        stage.RunUntil(() => stage.Arena.Of<HitLanded>().Any());
        Assert.False(stage.LeavesImages(Player));
        stage.RunUntil(() => stage.Arena[Rival].Position.X - stage.Arena[Player].Position.X > 700);
        stage.Arena.Attack(Player, FighterAction.Chase);
        stage.RunUntil(() => stage.Arena[Player].Status.Action == FighterAction.Chase);
        Assert.True(stage.LeavesImages(Player));
        float start = stage.Arena.Fighters.Time;
        stage.RunUntil(() => stage.Arena[Player].Status.Action != FighterAction.Chase);
        Assert.False(stage.LeavesImages(Player));

        float length = stage.Arena.Fighters.Time - start;
        int turns = (int)(length / (4 * Step));
        Assert.True(turns >= 1);
        Assert.InRange(stage.Count(FighterEffectKind.Dust), 2 * turns, 2 * turns + 2);
        Assert.All(stage.Shown.Where(effect => effect.Kind == FighterEffectKind.Dust), effect => Assert.True(effect.Direction.X > 0.99f && effect.Seat == Player));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_guarded_blow_raises_two_clouds_on_the_ground_only(int rate)
    {
        foreach ((float height, int clouds) in new[] { (0f, 2), (300f, 0) })
        {
            using var stage = new Stage(rate, 60, height, height);
            stage.Arena.Hold(Rival, new FighterOrders { Guard = true });
            stage.Update();
            for (int blow = 1; blow <= 2; blow++)
            {
                stage.Arena.Attack(Player, FighterAction.LaunchForward);
                int wanted = blow;
                stage.RunUntil(() => stage.Arena.Of<HitGuarded>().Count() == wanted);
                stage.Update();
                stage.RunUntil(() => stage.Arena[Player].Status is { Action: FighterAction.Stay, Condition: FighterCondition.Able });
                Assert.Equal(clouds * blow, stage.Count(FighterEffectKind.Dust));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void A_counter_leaves_images_while_it_comes_to_the_attacker(int rate)
    {
        using var stage = new Stage(rate, 60);
        stage.Arena.Attack(Player, FighterAction.LaunchUp);
        stage.Update();
        stage.RunUntil(() => stage.Arena.View(Rival).Incoming is { CanCounter: true });
        stage.Arena.Give(Rival, new FighterOrders { Counter = FighterAction.LaunchUp });
        stage.RunUntil(() => stage.Arena.Of<HitCountered>().Any());
        float seconds = 0;
        while (stage.LeavesImages(Rival))
        {
            stage.Update();
            seconds += 1f / rate;
        }

        Assert.InRange(seconds, MeleeValues.Settings.CounterApproachSeconds - 2f / rate, MeleeValues.Settings.CounterApproachSeconds + 2f / rate);
        Assert.False(stage.LeavesImages(Player));
    }

    [Theory]
    [MemberData(nameof(Rates))]
    public void Only_a_called_teammate_has_speed_lines_once_where_it_strikes(int rate)
    {
        using var stage = new Stage(rate, 400);
        Assert.True(stage.Arena.Fighters.Assist(Player, Rival));
        FighterAction launch = stage.Arena[Player].Status.Action;
        stage.RunUntil(() => stage.Arena.Of<HitLanded>().Any());
        FighterEffect lines = Assert.Single(stage.Shown, effect => effect.Kind == FighterEffectKind.SpeedLines);
        MeleeAttack attack = MeleeValues.Settings.Of(launch);
        Assert.Equal(400 - attack.StrikeDistance, lines.Position.X, 1f);

        using var other = new Stage(rate, 60);
        other.Arena.Attack(Player, launch);
        other.RunUntil(() => other.Arena.Of<HitLanded>().Any());
        Assert.Equal(0, other.Count(FighterEffectKind.SpeedLines));
    }

    [Theory]
    [InlineData(FighterAction.Strike, 1)]
    [InlineData(FighterAction.LaunchUp, 1)]
    [InlineData(FighterAction.RushForward, 1)]
    [InlineData(FighterAction.Chase, 0)]
    [InlineData(FighterAction.Shoot, 0)]
    public void The_aura_pulses_at_the_start_of_a_blow(FighterAction attack, int pulses)
    {
        using var stage = new Stage(60, 60);
        stage.Arena.Bus.Publish(new AttackStarted(0, Player, attack, false));
        Assert.Equal(pulses, stage.Count(FighterEffectKind.AuraPulse));
    }

    [Fact]
    public void The_flight_raises_the_dust_of_its_animations_on_the_ground_only()
    {
        foreach ((float height, bool isForward, int clouds) in new[] { (0f, true, 1), (0f, false, 1), (300f, true, 0) })
        {
            using var stage = new Stage(60, 400, height, height);
            stage.Arena.Hold(Player, Fly(forward: isForward, back: !isForward));
            stage.Update();
            stage.Send(Player, FighterAnimationEvents.Dust);
            Assert.Equal(clouds, stage.Count(FighterEffectKind.Dust));
            Assert.All(stage.Shown, effect => Assert.Equal(isForward ? 1 : -1, effect.Direction.X, 0.01f));
        }

        using var still = new Stage(60, 400);
        still.Update();
        still.Send(Player, FighterAnimationEvents.Dust);
        Assert.Empty(still.Shown);
    }

    [Fact]
    public void The_approach_of_an_attack_does_not_raise_the_dust_of_the_flight()
    {
        using var stage = new Stage(60, 400);
        stage.Arena.Attack(Player, FighterAction.LaunchUp);
        stage.Update();
        stage.Send(Player, FighterAnimationEvents.Dust);
        Assert.Equal(0, stage.Count(FighterEffectKind.Dust));
    }

    [Fact]
    public void The_smoke_of_a_fall_stays_on_the_ground_and_stops_with_the_battle()
    {
        var stage = new Stage(60, 400, 50);
        stage.Send(Player, FighterAnimationEvents.Smoke);
        FighterEffect smoke = Assert.Single(stage.Shown);
        Assert.Equal((FighterEffectKind.LaunchSmoke, 0f), (smoke.Kind, smoke.Position.Y));
        stage.Dispose();
        stage.Arena.Bus.Publish(new AttackStarted(0, Player, FighterAction.Strike, false));
        Assert.Single(stage.Shown);
    }

    [Fact]
    public void A_suspended_fighter_raises_no_dust()
    {
        using var stage = new Stage(60, 100);
        stage.Arena.Attack(Player, FighterAction.LaunchForward);
        stage.RunUntil(() => stage.Arena[Rival].Position.X - stage.Arena[Player].Position.X > 700);
        stage.Arena.Attack(Player, FighterAction.Chase);
        stage.RunUntil(() => stage.Count(FighterEffectKind.Dust) == 1);
        stage.Arena.Fighters.SetSuspended(Player, true);
        stage.Arena.Fighters.SetSuspended(Rival, true);
        for (int i = 0; i < 60; i++)
            stage.Update();
        Assert.Equal(1, stage.Count(FighterEffectKind.Dust));
    }
}
