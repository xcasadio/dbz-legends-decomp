using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The side a dash starts to, seen by the fighter, who faces the opponent.</summary>
public enum DashSide
{
    Up,

    /// <summary>Away from the opponent, and up.</summary>
    Back,
    Left,
    Right,
}

/// <summary>What a player, or another source of orders, asks a fighter for one update.</summary>
public readonly record struct FlightOrders
{
    /// <summary>"Up" is held, and it was pressed since the previous update.</summary>
    public bool Forward { get; init; }
    public bool ForwardPressed { get; init; }

    /// <summary>"Down" is held, and it was pressed since the previous update.</summary>
    public bool Back { get; init; }
    public bool BackPressed { get; init; }

    /// <summary>The button of the ki is held, and it was pressed since the previous update.</summary>
    public bool Power { get; init; }
    public bool PowerPressed { get; init; }

    /// <summary>A double tap was recognized since the previous update.</summary>
    public DashSide? Dash { get; init; }
}

/// <summary>Where a fighter is when an update starts, y up.</summary>
/// <param name="IsBlocked">In the previous update a wall, the ground or the ceiling left almost nothing of the wanted
/// movement.</param>
public readonly record struct FlightSituation(Vector3 Position, Vector3 OpponentPosition, bool IsBlocked = false);

/// <summary>The movement a fighter wants during an update. What moves the fighter decides how to obey.</summary>
/// <param name="Direction">A unit vector, or zero to stop at once.</param>
/// <param name="Speed">The speed to reach.</param>
/// <param name="Acceleration">How fast to reach it, or null for at once.</param>
public readonly record struct FlightMotion(Vector3 Direction, float Speed, float? Acceleration)
{
    public static readonly FlightMotion Stop = default;
}
