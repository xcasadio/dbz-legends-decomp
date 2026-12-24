using CasaEngine.Engine.Physics;

namespace DbzLegendsGame.Battle;

/// <summary>The collision profile of the fighters: the arena stops them, and they do not stop each other. The rules of the blows
/// decide what two fighters do when they meet.</summary>
public static class BattleCollision
{
    public const string FighterProfile = "Fighter";

    /// <summary>The volume of a fighter, centred on the point between its feet.</summary>
    public const float FighterSize = 50;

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
