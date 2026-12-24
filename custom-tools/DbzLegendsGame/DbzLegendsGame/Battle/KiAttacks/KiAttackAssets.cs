namespace DbzLegendsGame.Battle;

/// <summary>The assets of the ki attacks, by their id in the catalog.</summary>
public sealed record KiAttackAssets
{
    /// <summary>The directional animation of a ki blast.</summary>
    public required Guid Blast { get; init; }

    /// <summary>The charge flame: an animation that plays once, then one that loops.</summary>
    public required Guid ChargeFlameStart { get; init; }
    public required Guid ChargeFlame { get; init; }
    public required Guid HandGlow { get; init; }

    public required Guid AuraMotionModel { get; init; }
    public required Guid AuraTrailModel { get; init; }
    public required Guid AuraUprightModel { get; init; }

    /// <summary>The material of each colour of the aura.</summary>
    public required IReadOnlyList<Guid> AuraMaterials { get; init; }

    public required BattleEffectAssets Effects { get; init; }
}

/// <summary>The short effects. Those with a side spread, or go, to the right or to the left of the screen.</summary>
public sealed record BattleEffectAssets
{
    public required Guid Hit { get; init; }
    public required Guid GuardedHit { get; init; }
    public required Guid ComboHit { get; init; }
    public required Guid HeavyHitRight { get; init; }
    public required Guid HeavyHitLeft { get; init; }
    public required Guid BlastImpact { get; init; }
    public required Guid AttackSmoke { get; init; }
    public required Guid LaunchSmoke { get; init; }
    public required Guid Dust { get; init; }
    public required Guid SideDustRight { get; init; }
    public required Guid SideDustLeft { get; init; }
    public required Guid SpeedLines { get; init; }

    /// <summary>In the order they appear around a fighter that charges.</summary>
    public required IReadOnlyList<Guid> ChargeSparks { get; init; }

    public IEnumerable<Guid> All()
        => [Hit, GuardedHit, ComboHit, HeavyHitRight, HeavyHitLeft, BlastImpact, AttackSmoke, LaunchSmoke, Dust, SideDustRight, SideDustLeft, SpeedLines, .. ChargeSparks];
}
