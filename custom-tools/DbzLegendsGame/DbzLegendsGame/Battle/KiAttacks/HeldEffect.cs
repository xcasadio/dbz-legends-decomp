using CasaEngine.Framework.Assets.Sprites;
using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>An effect that stays as long as it is asked for: an animation that plays once, if it has one, then another that loops.</summary>
public sealed class HeldEffect
{
    private readonly AnimatedSpriteComponent _sprite;

    /// <param name="animations">The one that loops, last.</param>
    /// <param name="scale">The size of a pixel of the picture, in the world.</param>
    public HeldEffect(World world, string name, SpriteBlendMode blendMode, Vector2 scale, float depthOffset, params Guid[] animations)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(animations);
        _sprite = new AnimatedSpriteComponent
        {
            Name = name,
            OrientationMode = SpriteOrientationMode.FaceCamera,
            BlendMode = blendMode,
            Translucent = true,
            DepthOffset = depthOffset,
            LocalScale = new Vector3(scale, 1),
            CreatePhysicsForEachFrame = false,
        };
        _sprite.AnimationAssetIds.AddRange(animations);
        _sprite.AnimationFinished += (_, _) => _sprite.SetCurrentAnimation(_sprite.Animations.Count - 1, forceReset: true);
        Entity = new Entity { Name = name, RootComponent = _sprite, IsVisible = false, IsEnabled = false };
        world.AddEntity(Entity);
    }

    public Entity Entity { get; }

    /// <param name="position">Where it is, or null to hide it.</param>
    public void Show(Vector3? position)
    {
        bool isShown = position is not null;
        bool isNew = isShown && !Entity.IsVisible;
        if (Entity.IsVisible != isShown)
        {
            Entity.IsVisible = isShown;
            Entity.IsEnabled = isShown;
        }

        if (position is not { } place)
            return;
        _sprite.LocalPosition = place;
        if (!isNew)
            return;
        // A sprite that is not in the world yet starts its animation when it enters.
        if (_sprite.Animations.Count > 0)
            _sprite.SetCurrentAnimation(0, forceReset: true);
        _sprite.ResetInterpolation();
    }
}
