using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Cutscenes;
using CasaEngine.Framework.Effects;
using CasaEngine.Framework.Particles.Authoring;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Plays the short effects of a battle: each one ends by itself. The world makes them move.</summary>
public sealed class BattleEffects : IDisposable
{
    // The side view of the game covers an eighth of a turn.
    private static readonly float SideCosine = MathF.Cos(MathHelper.Pi / 8);

    private readonly CutsceneDirector _director;
    private readonly BattleEffectAssets _assets;
    private readonly BattleEffectSettings _settings;
    private readonly Random _random;
    private readonly Dictionary<Guid, AssetHandle<VisualEffectAsset>> _effects = [];
    private readonly List<IDisposable> _particles = [];
    private readonly List<int> _playing = [];

    /// <summary>Loads every effect, and keeps them until the end of the battle.</summary>
    public BattleEffects(World world, BattleEffectAssets assets, BattleEffectSettings settings, Random random)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        _director = world.CutsceneDirector;
        _assets = assets;
        _settings = settings;
        _random = random;
        AssetContentManager content = world.Game.AssetContentManager;
        foreach (Guid id in assets.All())
        {
            AssetHandle<VisualEffectAsset> effect = content.Acquire<VisualEffectAsset>(id);
            _effects.Add(id, effect);
            foreach (VisualEffectParticlesElement element in effect.Asset.Elements.OfType<VisualEffectParticlesElement>())
                _particles.Add(content.Acquire<ParticleEffectAsset>(element.ParticleAssetId));
        }
    }

    /// <summary>The effects that still play.</summary>
    public int Count
    {
        get
        {
            Forget();
            return _playing.Count;
        }
    }

    /// <summary>A light blow, somewhere on the body.</summary>
    /// <param name="ground">The ground point of the fighter it touches.</param>
    public void LightHit(Vector3 ground, bool isGuarded)
        => Play(isGuarded ? _assets.GuardedHit : _assets.Hit, Near(ground, _settings.HitPlace));

    /// <summary>Any other blow on a fighter who guards.</summary>
    public void GuardedHit(Vector3 position) => Play(_assets.GuardedHit, position);

    /// <summary>A blow of a rush.</summary>
    public void ComboHit(Vector3 position) => Play(_assets.ComboHit, position);

    /// <summary>A heavy blow: its sparks go towards the attacker.</summary>
    /// <param name="attacker">Where the attacker is.</param>
    /// <param name="cameraRight">The right of the screen, in the world.</param>
    public void HeavyHit(Vector3 position, Vector3 attacker, Vector3 cameraRight)
        => Play(Vector3.Dot(attacker - position, cameraRight) >= 0 ? _assets.HeavyHitRight : _assets.HeavyHitLeft, position);

    public void BlastImpact(Vector3 position) => Play(_assets.BlastImpact, position);

    public void AttackSmoke(Vector3 position) => Play(_assets.AttackSmoke, position);

    public void LaunchSmoke(Vector3 position) => Play(_assets.LaunchSmoke, position);

    public void SpeedLines(Vector3 position) => Play(_assets.SpeedLines, position);

    /// <summary>The dust behind a fighter that moves on the ground.</summary>
    /// <param name="direction">Where the fighter goes.</param>
    /// <param name="cameraRight">The right of the screen, in the world: a unit vector.</param>
    public void Dust(Vector3 position, Vector3 direction, Vector3 cameraRight)
    {
        float length = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
        float side = length > 0 ? (direction.X * cameraRight.X + direction.Z * cameraRight.Z) / length : 0;
        Play(side >= SideCosine ? _assets.SideDustRight : side <= -SideCosine ? _assets.SideDustLeft : _assets.Dust, position);
    }

    /// <summary>A spark around a fighter that charges.</summary>
    /// <param name="number">The sparks follow each other in order, then start again.</param>
    public void ChargeSpark(int number, Vector3 ground)
        => Play(_assets.ChargeSparks[number % _assets.ChargeSparks.Count], Near(ground, _settings.ChargeSparkPlace));

    /// <summary>Stops them all, and no other effect of the world: to call before a scene.</summary>
    public void StopAll()
    {
        foreach (int effect in _playing)
            _director.StopEffect(effect);
        _playing.Clear();
    }

    public void Dispose()
    {
        StopAll();
        foreach (AssetHandle<VisualEffectAsset> effect in _effects.Values)
            effect.Dispose();
        _effects.Clear();
        foreach (IDisposable particles in _particles)
            particles.Dispose();
        _particles.Clear();
    }

    private void Play(Guid effect, Vector3 position)
    {
        Forget();
        int id = _director.PlayEffect(_effects[effect].Asset, new EffectAnchorData { Position = position });
        // The engine logs why an effect does not start: a fight goes on without it.
        if (id != 0)
            _playing.Add(id);
    }

    private void Forget()
    {
        for (int i = _playing.Count - 1; i >= 0; i--)
        {
            if (!_director.IsEffectPlaying(_playing[i]))
                _playing.RemoveAt(i);
        }
    }

    private Vector3 Near(Vector3 ground, EffectPlace place) => ground + new Vector3(
        MathHelper.Lerp(-place.Horizontal, place.Horizontal, _random.NextSingle()),
        MathHelper.Lerp(place.MinimumHeight, place.MaximumHeight, _random.NextSingle()),
        MathHelper.Lerp(-place.Horizontal, place.Horizontal, _random.NextSingle()));
}
