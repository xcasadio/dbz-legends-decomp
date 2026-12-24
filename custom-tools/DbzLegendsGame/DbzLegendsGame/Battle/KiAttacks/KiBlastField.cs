using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Every ki blast in flight, with its sprite. A blast that ends is used again.</summary>
public sealed class KiBlastField
{
    private readonly World _world;
    private readonly Guid _animation;
    private readonly KiAttackSettings _settings;
    private readonly IKiBlastContacts _contacts;
    private readonly IHitResolver _hits;
    private readonly Random _random;
    private readonly Action<Vector3>? _impact;
    private readonly Action<Entity>? _added;
    private readonly List<Blast> _blasts = [];

    /// <param name="animation">The directional animation of a blast.</param>
    /// <param name="capacity">The blasts made at once; more are made when a fight needs them.</param>
    /// <param name="impact">Called where a blast touches a fighter.</param>
    /// <param name="added">Called with each new entity, for example to draw it between two steps.</param>
    public KiBlastField(World world, Guid animation, KiAttackSettings settings, IKiBlastContacts contacts, IHitResolver hits, Random random,
        int capacity, Action<Vector3>? impact = null, Action<Entity>? added = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(hits);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        _world = world;
        _animation = animation;
        _settings = settings;
        _contacts = contacts;
        _hits = hits;
        _random = random;
        _impact = impact;
        _added = added;
        while (_blasts.Count < capacity)
            Add();
    }

    /// <summary>The blasts it holds, in flight or not.</summary>
    public int Capacity => _blasts.Count;

    public int FlyingCount => _blasts.Count(blast => blast.Projectile.IsFlying);

    /// <param name="shooter">The seat of the fighter it comes from.</param>
    /// <param name="age">How long ago it left, in seconds: it is moved by that much.</param>
    /// <param name="time">The time of the battle now.</param>
    public void Launch(int shooter, float power, in KiBlastAim aim, float age, float time)
    {
        Blast blast = _blasts.Find(candidate => !candidate.Projectile.IsFlying) ?? Add();
        blast.Projectile.Launch(shooter, power, aim.Position, aim.Direction);
        Move(blast, age, time - age);
        blast.Show(isNew: true);
    }

    /// <summary>Moves the blasts. To call before the volleys: a blast that leaves is moved already.</summary>
    /// <param name="time">The time of the battle at the start of the update.</param>
    public void Update(float seconds, float time)
    {
        // An impact can launch or stop blasts.
        for (int i = 0; i < _blasts.Count; i++)
        {
            Blast blast = _blasts[i];
            if (!blast.Projectile.IsFlying)
                continue;
            Move(blast, seconds, time);
            blast.Show(isNew: false);
        }
    }

    /// <summary>Makes every blast disappear without an effect: to call before a scene.</summary>
    public void StopAll()
    {
        foreach (Blast blast in _blasts)
        {
            blast.Projectile.Stop();
            blast.Show(isNew: false);
        }
    }

    /// <summary>Takes its entities out of the world.</summary>
    public void Remove()
    {
        foreach (Blast blast in _blasts)
        {
            blast.Projectile.Stop();
            blast.Entity.Destroy();
        }

        _blasts.Clear();
    }

    private void Move(Blast blast, float seconds, float time)
    {
        blast.Projectile.Update(seconds, time);
        if (!blast.Projectile.IsFlying && blast.Projectile.End == KiBlastEnd.Fighter)
            _impact?.Invoke(blast.Projectile.Position);
    }

    private Blast Add()
    {
        var blast = new Blast(new KiBlastProjectile(_settings, _contacts, _hits, _random), _animation, _settings.Effects);
        _blasts.Add(blast);
        _world.AddEntity(blast.Entity);
        _added?.Invoke(blast.Entity);
        return blast;
    }

    private sealed class Blast
    {
        private readonly AnimatedSpriteComponent _sprite;

        public Blast(KiBlastProjectile projectile, Guid animation, BattleEffectSettings settings)
        {
            Projectile = projectile;
            _sprite = new AnimatedSpriteComponent
            {
                Name = "ki-blast",
                OrientationMode = SpriteOrientationMode.FaceCamera,
                LocalScale = new Vector3(settings.UnitsPerPixel),
                DepthOffset = settings.DepthOffset,
                CreatePhysicsForEachFrame = false,
            };
            _sprite.DirectionalAnimationAssetIds.Add(animation);
            Entity = new Entity { Name = "ki-blast", RootComponent = _sprite, IsVisible = false, IsEnabled = false };
        }

        public KiBlastProjectile Projectile { get; }

        public Entity Entity { get; }

        public void Show(bool isNew)
        {
            bool isFlying = Projectile.IsFlying;
            if (Entity.IsVisible != isFlying)
            {
                Entity.IsVisible = isFlying;
                Entity.IsEnabled = isFlying;
            }

            if (!isFlying)
                return;

            Vector3 direction = Projectile.Direction;
            _sprite.LocalPosition = Projectile.Position;
            // The forward of an entity is -Z: the side of the camera chooses the picture.
            _sprite.LocalOrientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-direction.X, -direction.Z));
            if (!isNew)
                return;

            // A sprite that is not in the world yet starts its animation when it enters.
            if (_sprite.DirectionalAnimations.Count > 0)
                _sprite.SetCurrentAnimation(_sprite.DirectionalAnimations[0], forceReset: true);
            _sprite.ResetInterpolation();
        }
    }
}
