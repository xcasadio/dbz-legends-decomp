using CasaEngine.Framework.Scene.World;

namespace DbzLegendsGame.Battle;

/// <summary>The script of the world where the melee is tried: an arena that starts <see cref="MeleeTrialMode"/>.</summary>
public sealed class MeleeTrialScript : ArenaScript
{
    public override void OnBeginPlay(World world)
    {
        base.OnBeginPlay(world);
        world.SetGameplayMode(new MeleeTrialMode(Settings));
    }
}
