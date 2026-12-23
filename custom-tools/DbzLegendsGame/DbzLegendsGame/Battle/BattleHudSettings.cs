namespace DbzLegendsGame.Battle;

/// <summary>The values of the display of a battle that change while it runs. Lengths are in pixels of the console.</summary>
public sealed record BattleHudSettings
{
    /// <summary>The bar of the health loses this much while it is late by <see cref="HealthFastGap"/> or more.</summary>
    public required float HealthFastPerSecond { get; init; }
    public required float HealthFastGap { get; init; }

    /// <summary>What it loses once it is nearer.</summary>
    public required float HealthSlowPerSecond { get; init; }

    /// <summary>A face stays this long after the attack or the reaction.</summary>
    public required float FaceSeconds { get; init; }

    /// <summary>The first length of a chain that is shown.</summary>
    public required int MinimumCombo { get; init; }
    public required int MaximumCombo { get; init; }

    /// <summary>The banner of the longest chain comes in, then stays.</summary>
    public required float RecordMoveSeconds { get; init; }
    public required float RecordHoldSeconds { get; init; }

    /// <summary>The colours of the gauge scroll at the lowest speed, and up to the highest while their team gains ground.</summary>
    public required float GaugeScrollMinimum { get; init; }
    public required float GaugeScrollMaximum { get; init; }
    public required float GaugeScrollAcceleration { get; init; }

    /// <summary>How fast the gauge forgets that a team gained ground, in units of POWER BALANCE.</summary>
    public required float GaugeFollowPerSecond { get; init; }

    /// <summary>The colours repeat after this length.</summary>
    public required float GaugeScrollLength { get; init; }
}
