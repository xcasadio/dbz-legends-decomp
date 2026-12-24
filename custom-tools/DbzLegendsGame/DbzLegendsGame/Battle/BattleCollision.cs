using CasaEngine.Engine.Physics;
using CasaEngine.Framework.Scene.Entities.Components;

namespace DbzLegendsGame.Battle;

/// <summary>The collision profile of the fighters: the arena stops them, and they do not stop each other. The rules of the blows
/// decide what two fighters do when they meet.</summary>
public static class BattleCollision
{
    public const string FighterProfile = "Fighter";

    /// <summary>The volume of a fighter, centred on the point between its feet.</summary>
    public const float FighterSize = 50;

    /// <summary>The gap the controller keeps with the arena. The sweeps of the physics are wrong by up to 0.13 for a volume of this
    /// size: with a smaller gap the fighter ends inside a limit, and no movement gets it out.</summary>
    public const float FighterSkin = 0.25f;

    /// <summary>Gives the controller of a fighter its profile and the size of its volume.</summary>
    public static void Fit(CharacterControllerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.ProfileName = FighterProfile;
        settings.Radius = FighterSize / 2;
        settings.Height = FighterSize;
        settings.SkinWidth = FighterSkin;
    }

    /// <summary>Adds the profile to the ones of the project. The editor starts the plugin again with the same table.</summary>
    public static void Register(CollisionProfileTable profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        if (profiles.TryGetProfileId(FighterProfile, out _))
            return;
        profiles.AddProfile(new CollisionProfile(FighterProfile, CollisionChannels.Pawn)
            .SetResponseToAllChannels(CollisionResponse.Block)
            .SetResponse(CollisionChannels.Pawn, CollisionResponse.Ignore));
    }
}
