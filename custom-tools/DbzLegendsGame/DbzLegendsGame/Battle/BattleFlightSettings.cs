namespace DbzLegendsGame.Battle;

/// <summary>The flight values that all the fighters share, in seconds and in world units.</summary>
public sealed record BattleFlightSettings
{
    /// <summary>From rest to the maximum speed, at a constant acceleration.</summary>
    public required float AccelerationSeconds { get; init; }

    /// <summary>The aura multiplies the maximum speeds by this factor.</summary>
    public required float AuraSpeedFactor { get; init; }

    /// <summary>A fighter that goes forward stops at this distance of the opponent.</summary>
    public required float ApproachDistance { get; init; }

    public required float DashSpeed { get; init; }
    public required float DashSeconds { get; init; }

    /// <summary>
    /// A side dash turns around the opponent and goes away from it: this is the angle between its direction and the circle
    /// around the opponent. At 0 the distance stays the same.
    /// </summary>
    public required float SideDashDegrees { get; init; }

    /// <summary>The slope of a dash away from the opponent, above the horizon.</summary>
    public required float BackDashDegrees { get; init; }

    public required float StartKi { get; init; }
    public required float MaximumKi { get; init; }
    public required float ChargeKiPerSecond { get; init; }

    /// <summary>Under this ki, a fighter is exhausted.</summary>
    public required float ExhaustionKi { get; init; }

    /// <summary>The time an exhausted fighter cannot act.</summary>
    public required float ExhaustionSeconds { get; init; }

    /// <summary>The ki at the end of the exhaustion.</summary>
    public required float RecoveredKi { get; init; }
}
