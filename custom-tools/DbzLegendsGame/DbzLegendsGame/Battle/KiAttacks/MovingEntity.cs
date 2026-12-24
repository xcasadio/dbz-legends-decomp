using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;

namespace DbzLegendsGame.Battle;

/// <summary>Makes the entities that the battle moves itself.</summary>
internal static class MovingEntity
{
    /// <summary>Makes a hidden entity. The engine takes a model or an animated sprite for a still decoration, and would go on
    /// looking for it where it entered the world: out of the view of the camera, it would not be drawn.</summary>
    public static Entity Create(string name, SceneComponent root, bool isEnabled = true)
    {
        var entity = new Entity { Name = name, RootComponent = root, IsVisible = false, IsEnabled = isEnabled };
        entity.ApplyExplicitPolicies(EntityPolicySet.DynamicDefault);
        return entity;
    }
}
