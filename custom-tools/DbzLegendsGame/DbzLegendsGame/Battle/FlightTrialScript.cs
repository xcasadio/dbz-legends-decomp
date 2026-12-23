using CasaEngine.Framework.Scene.World;

namespace DbzLegendsGame.Battle;

/// <summary>The script of the worlds where the flight is tried: an arena that starts <see cref="FlightTrialMode"/>.</summary>
public sealed class FlightTrialScript : ArenaScript
{
    public override void OnBeginPlay(World world)
    {
        base.OnBeginPlay(world);
        world.SetGameplayMode(new FlightTrialMode(Settings));
    }
}
