using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The still images a fighter leaves behind it, which fade. Each one keeps the directional animation, so that every camera sees
/// the right side of it. The number of images does not depend on how the time is cut.
/// </summary>
public sealed class FighterAfterimages
{
    private readonly AnimatedSpriteComponent _fighter;
    private readonly BattleEffectSettings _settings;
    private readonly Image[] _images;
    private float _leavingSeconds;
    private int _left;

    /// <param name="fighter">The sprite of the fighter.</param>
    public FighterAfterimages(World world, AnimatedSpriteComponent fighter, BattleEffectSettings settings)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(fighter);
        ArgumentNullException.ThrowIfNull(settings);
        _fighter = fighter;
        _settings = settings;
        _images = new Image[settings.MaximumAfterimages];
        for (int i = 0; i < _images.Length; i++)
        {
            _images[i] = new Image(fighter);
            world.AddEntity(_images[i].Entity);
        }
    }

    public IEnumerable<Entity> Entities => _images.Select(image => image.Entity);

    /// <summary>To call after the fighter moved.</summary>
    /// <param name="isLeaving">The fighter leaves images now.</param>
    public void Update(bool isLeaving, float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        foreach (Image image in _images)
            image.Update(seconds, _settings.AfterimageSeconds);

        if (!isLeaving)
        {
            _leavingSeconds = 0;
            _left = 0;
            return;
        }

        // The first one comes at once.
        while (_left * _settings.AfterimageSpacingSeconds <= _leavingSeconds)
        {
            _left++;
            Array.Find(_images, image => !image.Entity.IsVisible)?.Copy(_fighter);
        }

        _leavingSeconds += seconds;
    }

    /// <summary>Hides them at once.</summary>
    public void Stop()
    {
        foreach (Image image in _images)
            image.Hide();
    }

    private sealed class Image
    {
        private readonly AnimatedSpriteComponent _sprite;
        private float _age;

        public Image(AnimatedSpriteComponent fighter)
        {
            _sprite = new AnimatedSpriteComponent
            {
                Name = "afterimage",
                OrientationMode = fighter.OrientationMode,
                BlendMode = SpriteBlendMode.Additive,
                Translucent = true,
                DepthOffset = fighter.DepthOffset,
                CreatePhysicsForEachFrame = false,
                // It is a still image: only its colour changes.
                IsPlaybackPaused = true,
            };
            _sprite.DirectionalAnimationAssetIds.AddRange(fighter.DirectionalAnimationAssetIds);
            Entity = new Entity { Name = "afterimage", RootComponent = _sprite, IsVisible = false };
        }

        public Entity Entity { get; }

        public void Copy(AnimatedSpriteComponent fighter)
        {
            _age = 0;
            Entity.IsVisible = true;
            _sprite.LocalPosition = fighter.Position;
            _sprite.LocalOrientation = fighter.Orientation;
            _sprite.LocalScale = fighter.Scale;
            _sprite.Color = Color.White;
            _sprite.ResetInterpolation();
            if (fighter.CurrentDirectionalAnimation is not { } animation)
                return;
            _sprite.SetCurrentAnimation(animation.DirectionalAnimation2dData.Name, forceReset: true);
            _sprite.SeekCurrentAnimation(fighter.CurrentAnimationTimeSeconds);
        }

        public void Update(float seconds, float length)
        {
            if (!Entity.IsVisible)
                return;
            _age += seconds;
            float brightness = 1 - _age / length;
            if (brightness <= 0)
                Hide();
            else
                // An additive sprite does not read its alpha: a darker colour adds less.
                _sprite.Color = new Color(brightness, brightness, brightness);
        }

        public void Hide() => Entity.IsVisible = false;
    }
}
