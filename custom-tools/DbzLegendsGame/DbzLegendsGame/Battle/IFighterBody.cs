using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The body of a fighter in the world. The rules read where it is and say how it wants to move; the world moves it, with
/// its collisions.</summary>
public interface IFighterBody
{
    /// <summary>The point between the feet, y up.</summary>
    Vector3 Position { get; }

    /// <summary>In the last movement a wall, the ground or the ceiling left almost nothing of the wanted one.</summary>
    bool IsBlocked { get; }

    bool IsOnGround { get; }

    /// <summary>The movement wanted for the next <paramref name="seconds"/>.</summary>
    void Move(in FlightMotion motion, float seconds);

    void Teleport(Vector3 position);
}
