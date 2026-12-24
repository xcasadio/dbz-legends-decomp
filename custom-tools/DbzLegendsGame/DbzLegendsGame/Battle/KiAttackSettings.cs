namespace DbzLegendsGame.Battle;

/// <summary>The values of the ki blasts and of the aura that all the fighters share, in seconds, world units and degrees.</summary>
public sealed record KiAttackSettings
{
    /// <summary>The time to a full charge.</summary>
    public required float ChargeSeconds { get; init; }

    /// <summary>The blasts of the shortest charge.</summary>
    public required int MinimumShots { get; init; }
    public required float ShotsPerSecond { get; init; }
    public required float BlastSpeed { get; init; }
    public required float BlastSeconds { get; init; }

    /// <summary>The radius of the sphere that looks for a contact.</summary>
    public required float BlastRadius { get; init; }

    /// <summary>The spread by charge, the shortest charge first.</summary>
    public required IReadOnlyList<KiBlastSpread> Spreads { get; init; }

    /// <summary>A deflected blast turns by this much at most, up or down and to each side.</summary>
    public required float MaximumDeflectionDegrees { get; init; }

    /// <summary>Under this slope below the horizon, the blast leaves from the low hand.</summary>
    public required float LowAimDegrees { get; init; }

    /// <summary>Over this slope above the horizon, the blast leaves from the high hand.</summary>
    public required float HighAimDegrees { get; init; }

    public required AuraSettings Aura { get; init; }

    public required BattleEffectSettings Effects { get; init; }
}

/// <summary>The size and the places of the effects of a battle.</summary>
public sealed record BattleEffectSettings
{
    /// <summary>The scale of the sprites; the visual effects have it already.</summary>
    public required float UnitsPerPixel { get; init; }

    /// <summary>Where the spark of a light blow is.</summary>
    public required EffectPlace HitPlace { get; init; }

    public required EffectPlace ChargeSparkPlace { get; init; }

    /// <summary>The time between two sparks of a charge.</summary>
    public required float ChargeSparkSeconds { get; init; }

    /// <summary>How much nearer to the camera an effect is drawn, so that the fighter it touches does not hide it. The visual
    /// effects have it already.</summary>
    public required float DepthOffset { get; init; }

    /// <summary>The still images one fighter can leave at the same time.</summary>
    public required int MaximumAfterimages { get; init; }

    /// <summary>The time between two still images of a fighter, and the time each one takes to fade.</summary>
    public required float AfterimageSpacingSeconds { get; init; }
    public required float AfterimageSeconds { get; init; }
}

/// <summary>A place at random around a fighter, from its ground point.</summary>
/// <param name="Horizontal">The largest distance along each of the two horizontal axes.</param>
public readonly record struct EffectPlace(float Horizontal, float MinimumHeight, float MaximumHeight);

/// <summary>How far from the opponent the blasts of a charge aim, at random.</summary>
/// <param name="FromSeconds">The charge it starts at.</param>
/// <param name="Horizontal">The largest distance along each of the two horizontal axes.</param>
/// <param name="Vertical">The largest distance in height.</param>
public sealed record KiBlastSpread(float FromSeconds, float Horizontal, float Vertical);

/// <summary>How the aura appears, moves and disappears. A scale of 1 is the size of the fighter's aura; a brightness of 1 shows
/// the colours of the picture.</summary>
public sealed record AuraSettings
{
    public required float TurnDegreesPerSecond { get; init; }
    public required float Brightness { get; init; }

    /// <summary>The brightness of the trail, whose drawing goes from black to this.</summary>
    public required float TrailBrightness { get; init; }

    /// <summary>The time the form of a moving fighter takes to appear. The next three values count from its start.</summary>
    public required float MotionAppearSeconds { get; init; }

    /// <summary>Added to the scales of the model, not multiplied.</summary>
    public required LinearRamp MotionAppearScale { get; init; }
    public required LinearRamp MotionAppearBrightness { get; init; }

    /// <summary>The scale of the trail along the movement, from the end of the appearance to the scale of the aura.</summary>
    public required LinearRamp TrailLength { get; init; }

    /// <summary>How the form of a still fighter appears.</summary>
    public required AuraPulseStart UprightAppear { get; init; }

    /// <summary>The slowest and the fastest pulse at the start of an advanced attack.</summary>
    public required AuraPulseStart WeakestAttackPulse { get; init; }
    public required AuraPulseStart StrongestAttackPulse { get; init; }

    /// <summary>What the speeds of a pulse lose, per second.</summary>
    public required float PulseDeceleration { get; init; }

    public required float FadeSeconds { get; init; }
    public required LinearRamp FadeBrightness { get; init; }

    /// <summary>Added to the scales of the model: the form of a moving fighter grows, the other one shrinks.</summary>
    public required LinearRamp MotionFadeScale { get; init; }
    public required LinearRamp UprightFadeScale { get; init; }
    public required LinearRamp UprightFadeHeightScale { get; init; }
}

/// <summary>A value that changes at a constant speed.</summary>
public readonly record struct LinearRamp(float Start, float PerSecond)
{
    public float At(float seconds) => Start + PerSecond * seconds;
}

/// <summary>The start of a pulse: a factor of the size of the aura, and its speeds per second in width and in height.</summary>
public readonly record struct AuraPulseStart(float Factor, float Speed, float HeightSpeed);
