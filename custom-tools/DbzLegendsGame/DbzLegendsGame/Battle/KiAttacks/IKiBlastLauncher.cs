using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Where the blasts of a volley go.</summary>
public interface IKiBlastLauncher
{
    void Launch(in KiBlastShot shot);
}

/// <summary>A blast that leaves.</summary>
/// <param name="AimOffset">Added to the place of the opponent.</param>
/// <param name="Age">The time since it left, in seconds: a long update can hold several departures.</param>
public readonly record struct KiBlastShot(Vector3 AimOffset, float Age);
