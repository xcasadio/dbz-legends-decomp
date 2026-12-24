using CasaEngine.Framework.Scene.World;

namespace DbzLegendsGame.Battle;

/// <summary>The script of the world where the display is tried: an arena that starts <see cref="HudTrialMode"/>.</summary>
public sealed class HudTrialScript : ArenaScript
{
    public override void OnBeginPlay(World world)
    {
        base.OnBeginPlay(world);
        world.SetGameplayMode(new HudTrialMode());
    }
}
