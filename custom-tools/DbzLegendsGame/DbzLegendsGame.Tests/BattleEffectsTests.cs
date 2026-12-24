using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Scene.Entities;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

/// <summary>The short effects in a world of the engine, with small effects made here.</summary>
public sealed class BattleEffectsTests : IDisposable
{
    private readonly EffectWorld _world = new();
    private readonly HeadlessWorld _headless;
    private readonly BattleEffectAssets _assets;
    private readonly BattleEffects _effects;

    public BattleEffectsTests()
    {
        _headless = _world.Headless;
        _assets = _world.Assets;
        _effects = new BattleEffects(_headless.World, _assets, KiAttackValues.Settings.Effects, new Random(1));
    }

    public void Dispose()
    {
        _effects.Dispose();
        _world.Dispose();
    }

    /// <summary>The entities of the effects that play.</summary>
    private List<Entity> Playing() => [.. _headless.World.Entities.Where(entity => !entity.ToBeRemoved)];

    private Vector3 PlaceOf(Action play)
    {
        play();
        _headless.Run(1 / 60.0, 60);
        Vector3 place = Assert.Single(Playing()).RootComponent.Position;
        _effects.StopAll();
        _headless.Run(1 / 30.0, 60);
        Assert.Empty(Playing());
        return place;
    }

    public static TheoryData<string> Names =>
        ["hit", "guarded", "combo", "heavy", "impact", "attack-smoke", "launch-smoke", "speed-lines", "dust", "spark"];

    private void Play(string name)
    {
        var place = new Vector3(10, 20, 30);
        switch (name)
        {
            case "hit": _effects.LightHit(place, isGuarded: false); break;
            case "guarded": _effects.LightHit(place, isGuarded: true); break;
            case "combo": _effects.ComboHit(place); break;
            case "heavy": _effects.HeavyHit(place, Vector3.Zero, Vector3.UnitX); break;
            case "impact": _effects.BlastImpact(place); break;
            case "attack-smoke": _effects.AttackSmoke(place); break;
            case "launch-smoke": _effects.LaunchSmoke(place); break;
            case "speed-lines": _effects.SpeedLines(place); break;
            case "dust": _effects.Dust(place, Vector3.UnitZ, Vector3.UnitX); break;
            case "spark": _effects.ChargeSpark(0, place); break;
            default: throw new ArgumentOutOfRangeException(nameof(name));
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void An_effect_ends_and_leaves_nothing_in_the_world(string name)
    {
        Play(name);
        _headless.Run(1 / 60.0, 60);
        Assert.Equal(1, _effects.Count);
        Assert.NotEmpty(Playing());

        _headless.Run(3, 60);
        Assert.Equal(0, _effects.Count);
        Assert.Empty(Playing());
    }

    [Fact]
    public void Stopping_the_effects_leaves_the_others_of_the_world()
    {
        CutsceneDirector director = _headless.World.CutsceneDirector;
        using AssetHandle<VisualEffectAsset> other = _world.Content.Acquire<VisualEffectAsset>(_assets.SpeedLines);
        int kept = director.PlayEffect(other.Asset, new EffectAnchorData { Position = Vector3.Zero });
        _effects.BlastImpact(Vector3.Zero);
        _effects.AttackSmoke(Vector3.Zero);
        _headless.Run(1 / 60.0, 60);

        _effects.StopAll();
        Assert.Equal(0, _effects.Count);
        Assert.True(director.IsEffectPlaying(kept));
    }

    [Fact]
    public void A_light_blow_and_a_spark_appear_somewhere_on_the_body()
    {
        var ground = new Vector3(100, 10, -50);
        for (int i = 0; i < 20; i++)
        {
            Vector3 hit = PlaceOf(() => _effects.LightHit(ground, isGuarded: false)) - ground;
            Assert.InRange(hit.X, -5, 5);
            Assert.InRange(hit.Y, 25, 35);
            Assert.InRange(hit.Z, -5, 5);
            Vector3 spark = PlaceOf(() => _effects.ChargeSpark(i, ground)) - ground;
            Assert.InRange(spark.X, -20, 20);
            Assert.InRange(spark.Y, 0, 70);
            Assert.InRange(spark.Z, -20, 20);
        }
    }

    [Theory]
    [InlineData(1, 0, "dust-right")]
    [InlineData(-1, 0, "dust-left")]
    [InlineData(0, 1, "dust")]
    [InlineData(1, 0.3f, "dust-right")]
    [InlineData(1, 0.5f, "dust")]
    public void The_dust_follows_the_side_of_the_screen(float x, float z, string expected)
        => Assert.Equal(expected, NameOf(() => _effects.Dust(Vector3.Zero, new Vector3(x, 0, z), Vector3.UnitX)));

    [Theory]
    [InlineData(50, "heavy-right")]
    [InlineData(-50, "heavy-left")]
    public void The_sparks_of_a_heavy_blow_go_towards_the_attacker(float attacker, string expected)
        => Assert.Equal(expected, NameOf(() => _effects.HeavyHit(Vector3.Zero, new Vector3(attacker, 0, 0), Vector3.UnitX)));

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void The_number_of_charge_sparks_does_not_depend_on_the_frame_rate(int rate)
    {
        var sparks = new ChargeSparks(_effects, KiAttackValues.Settings.Effects);
        // Less than the length of one effect, so that they all still play.
        for (int i = 0; i < rate * 3 / 10; i++)
            sparks.Update(true, Vector3.Zero, 1f / rate);

        // One at once, then one every tenth of a second or so.
        Assert.Equal(3, _effects.Count);
        sparks.Update(false, Vector3.Zero, 1f / rate);
        Assert.Equal(3, _effects.Count);
    }

    private string NameOf(Action play)
    {
        play();
        _headless.Run(1 / 60.0, 60);
        return _world.NameOf(Assert.Single(Playing()))!;
    }
}
