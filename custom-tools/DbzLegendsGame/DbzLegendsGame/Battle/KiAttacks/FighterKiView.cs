using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>What a fighter does that its ki shows.</summary>
/// <param name="Movement">Where it goes; zero when it stays.</param>
/// <param name="IsCharging">It loads its ki.</param>
/// <param name="ShootingHand">Where its hand is while it loads or fires a volley.</param>
/// <param name="LeavesImages">It moves so fast that it leaves images behind it.</param>
public readonly record struct FighterKiPose(
    bool HasAura, Vector3 Movement, bool IsCharging = false, Vector3? ShootingHand = null, bool LeavesImages = false);

/// <summary>
/// Shows the ki of one fighter: its aura, the flame and the sparks while it loads its ki, the glow of the hand that shoots, and
/// the images it leaves behind it.
/// </summary>
public sealed class FighterKiView
{
    private readonly FighterAuraView _aura;
    private readonly ChargeSparks _sparks;
    private readonly HeldEffect _flame;
    private readonly HeldEffect _glow;
    private readonly FighterAfterimages _images;
    private FighterKiPose _pose;

    /// <param name="fighter">The sprite of the fighter.</param>
    public FighterKiView(World world, AnimatedSpriteComponent fighter, KiAttackAssets assets, KiAttackSettings settings,
        FighterKiAttackStats stats, BattleEffects effects, Random random)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        BattleEffectSettings common = settings.Effects;
        _aura = new FighterAuraView(world, assets, settings.Aura, stats, random);
        _sparks = new ChargeSparks(effects, common);
        _flame = new HeldEffect(world, "charge-flame", SpriteBlendMode.AlphaBlend, new Vector2(stats.FlameWidth, stats.FlameHeight),
            common.DepthOffset, assets.ChargeFlameStart, assets.ChargeFlame);
        _glow = new HeldEffect(world, "hand-glow", SpriteBlendMode.Additive, new Vector2(common.UnitsPerPixel), common.DepthOffset, assets.HandGlow);
        _images = new FighterAfterimages(world, fighter, common);
    }

    /// <summary>What to draw between two steps, like the fighter. Its still images stay out of it.</summary>
    public IEnumerable<Entity> SmoothEntities => [.. _aura.Entities, _flame.Entity, _glow.Entity];

    /// <param name="ground">The point between the feet of the fighter.</param>
    public void Update(in FighterKiPose pose, Vector3 ground, float seconds)
    {
        _pose = pose;
        _aura.Update(pose.HasAura, pose.Movement, seconds);
        _sparks.Update(pose.IsCharging, ground, seconds);
        _images.Update(pose.LeavesImages, seconds);
    }

    /// <summary>The start of an advanced attack.</summary>
    public void Pulse() => _aura.Pulse();

    /// <param name="ground">The point between the feet of the fighter, after it moved.</param>
    public void Place(Vector3 ground)
    {
        _aura.Place(ground);
        _flame.Show(_pose.IsCharging ? ground : null);
        _glow.Show(_pose.ShootingHand);
    }

    /// <summary>Hides everything at once: before a scene, or when the fighter leaves the battle.</summary>
    public void Stop()
    {
        _pose = default;
        _aura.Stop();
        _flame.Show(null);
        _glow.Show(null);
        _images.Stop();
    }

    /// <summary>Takes its entities out of the world.</summary>
    public void Remove()
    {
        foreach (Entity entity in SmoothEntities.Concat(_images.Entities))
            entity.Destroy();
    }
}
