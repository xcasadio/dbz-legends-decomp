using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>What a fighter does that its ki shows.</summary>
/// <param name="Ground">The point between its feet.</param>
/// <param name="Movement">Where it goes; zero when it stays.</param>
/// <param name="IsCharging">It loads its ki.</param>
public readonly record struct FighterKiPose(Vector3 Ground, bool HasAura, Vector3 Movement, bool IsCharging);

/// <summary>Shows the ki of one fighter: its aura, and the sparks around it while it loads its ki.</summary>
public sealed class FighterKiView
{
    private readonly FighterAuraView _aura;
    private readonly ChargeSparks _sparks;

    public FighterKiView(World world, KiAttackAssets assets, KiAttackSettings settings, FighterKiAttackStats stats, BattleEffects effects, Random random)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _aura = new FighterAuraView(world, assets, settings.Aura, stats, random);
        _sparks = new ChargeSparks(effects, settings.Effects);
    }

    /// <summary>What to draw between two steps, like the fighter.</summary>
    public IEnumerable<Entity> Entities => _aura.Entities;

    public void Update(in FighterKiPose pose, float seconds)
    {
        _aura.Update(pose.HasAura, pose.Movement, seconds);
        _sparks.Update(pose.IsCharging, pose.Ground, seconds);
    }

    /// <summary>The start of an advanced attack.</summary>
    public void Pulse() => _aura.Pulse();

    /// <param name="ground">The point between the feet of the fighter, after it moved.</param>
    public void Place(Vector3 ground) => _aura.Place(ground);

    /// <summary>Hides everything at once: before a scene, or when the fighter leaves the battle.</summary>
    public void Stop() => _aura.Stop();

    /// <summary>Takes its entities out of the world.</summary>
    public void Remove() => _aura.Remove();
}
