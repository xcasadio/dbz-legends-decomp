using System.Text.Json;
using System.Text.Json.Serialization;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The melee values that all the fighters share, in seconds and in world units.</summary>
public sealed record BattleMeleeSettings : IJsonOnDeserialized
{
    /// <summary>The ki a fighter needs to chase, to launch out of a rush, to counter and to escape.</summary>
    public required float ActionKi { get; init; }

    /// <summary>A blow sweeps the space from behind the attacker to in front of it, at this height above its feet. It touches
    /// the body of the opponent.</summary>
    public required float BlowBackLength { get; init; }
    public required float BlowFrontLength { get; init; }
    public required float BlowHeight { get; init; }

    /// <summary>The launch down sweeps the space under the feet of the attacker instead.</summary>
    public required float DownBlowLength { get; init; }

    /// <summary>At the end of its approach, an attacker joins an opponent that is at this distance at most.</summary>
    public required float CatchDistance { get; init; }

    /// <summary>The speed to join the opponent, at the end of an approach, in a chain and in a rush.</summary>
    public required float HomingSpeed { get; init; }

    public required MeleeAttack Strike { get; init; }
    public required MeleeAttack LaunchUp { get; init; }
    public required MeleeAttack LaunchDown { get; init; }
    public required MeleeAttack LaunchForward { get; init; }
    public required MeleeRush Rush { get; init; }
    public required MeleeChase Chase { get; init; }
    public required MeleeDust Dust { get; init; }
    public required MeleeReactions Reactions { get; init; }
    public required MeleeCombo Combo { get; init; }

    /// <summary>How long before a blow the counter can be asked for.</summary>
    public required float CounterSeconds { get; init; }

    /// <summary>The approach of the launch that answers a countered one. It joins the opponent at any distance.</summary>
    public required float CounterApproachSeconds { get; init; }

    public required float EscapeSeconds { get; init; }
    public required float EscapeSpeed { get; init; }

    /// <summary>After a hit, the fighter keeps facing the same opponent.</summary>
    public required float TargetLockSeconds { get; init; }

    /// <summary>What a ki blast of power 1 adds to POWER BALANCE.</summary>
    public required float ShotGauge { get; init; }

    /// <summary>The strike or one of the three launches.</summary>
    public MeleeAttack Of(FighterAction attack) => attack switch
    {
        FighterAction.Strike => Strike,
        FighterAction.LaunchUp => LaunchUp,
        FighterAction.LaunchDown => LaunchDown,
        FighterAction.LaunchForward => LaunchForward,
        _ => throw new ArgumentOutOfRangeException(nameof(attack), attack, "This attack is not a single blow."),
    };

    void IJsonOnDeserialized.OnDeserialized()
    {
        MeleeCheck.Positive(ActionKi, BlowFrontLength, DownBlowLength, CatchDistance, HomingSpeed, CounterSeconds, CounterApproachSeconds, EscapeSeconds, EscapeSpeed,
            TargetLockSeconds, ShotGauge);
        MeleeCheck.NotNegative(BlowBackLength, BlowHeight);
    }
}

/// <summary>An attack of one blow. Its times start at the end of the approach, when the fighter strikes.</summary>
public sealed record MeleeAttack : IJsonOnDeserialized
{
    /// <summary>The fighter gathers itself before the approach.</summary>
    public required float WindupSeconds { get; init; }
    public required float ApproachSeconds { get; init; }
    public required float ApproachSpeed { get; init; }

    /// <summary>The fighter also goes up during the approach.</summary>
    public required float ApproachRiseSpeed { get; init; }

    /// <summary>The place of the fighter when it strikes: in front of the opponent, and above it.</summary>
    public required float StrikeDistance { get; init; }
    public required float StrikeHeight { get; init; }

    /// <summary>The blow can land from the first of these times to the second.</summary>
    public required float HitStartSeconds { get; init; }
    public required float HitEndSeconds { get; init; }

    /// <summary>What is left of the attack after the blow landed. A strike is not made shorter by its blow.</summary>
    public required float? AfterHitSeconds { get; init; }

    /// <summary>The length of the attack when the blow does not land.</summary>
    public required float MissSeconds { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        MeleeCheck.NotNegative(WindupSeconds, ApproachSeconds, ApproachSpeed, ApproachRiseSpeed, StrikeDistance, StrikeHeight, HitStartSeconds,
            AfterHitSeconds ?? 0);
        if (!(HitStartSeconds < HitEndSeconds && HitEndSeconds <= MissSeconds))
            throw new JsonException("The blow of an attack must start before it ends, and end before the attack does.");
    }
}

/// <summary>An attack of many blows, that the opponent only leaves by escaping.</summary>
public sealed record MeleeRush : IJsonOnDeserialized
{
    public required int Blows { get; init; }
    public required float BlowSeconds { get; init; }

    /// <summary>The length of the rush, with its end after the last blow.</summary>
    public required float Seconds { get; init; }

    /// <summary>The distance to the opponent.</summary>
    public required float Distance { get; init; }

    /// <summary>The time of a turn around the opponent, in the two rushes that turn.</summary>
    public required float TurnSeconds { get; init; }

    /// <summary>The rush forward sways to each side by this distance, and comes back in this time.</summary>
    public required float SwayDistance { get; init; }
    public required float SwaySeconds { get; init; }

    /// <summary>How fast the opponent rises in a clockwise rush, sinks in a counterclockwise one, and moves back in the
    /// other.</summary>
    public required float RiseSpeed { get; init; }
    public required float SinkSpeed { get; init; }
    public required float PushSpeed { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        MeleeCheck.Positive(Blows, BlowSeconds, Distance, TurnSeconds, SwaySeconds);
        MeleeCheck.NotNegative(SwayDistance, RiseSpeed, SinkSpeed, PushSpeed);
        if (!(Blows * BlowSeconds <= Seconds))
            throw new JsonException("A rush must be longer than its blows.");
    }
}

/// <summary>The flight after an opponent that was launched.</summary>
public sealed record MeleeChase : IJsonOnDeserialized
{
    public required float Speed { get; init; }

    /// <summary>The chase ends at this distance of the opponent.</summary>
    public required float Distance { get; init; }

    /// <summary>It lasts this long at least: at first, the opponent is still near.</summary>
    public required float MinimumSeconds { get; init; }

    void IJsonOnDeserialized.OnDeserialized() => MeleeCheck.Positive(Speed, Distance, MinimumSeconds);
}

/// <summary>The dust of a fighter that slides on the ground.</summary>
public sealed record MeleeDust : IJsonOnDeserialized
{
    /// <summary>The time between two clouds.</summary>
    public required float SpacingSeconds { get; init; }

    /// <summary>A chase raises dust for the first of these times, then again each time the second one has passed.</summary>
    public required float ChaseSeconds { get; init; }
    public required float ChaseCycleSeconds { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        MeleeCheck.Positive(SpacingSeconds, ChaseSeconds);
        if (!(ChaseSeconds <= ChaseCycleSeconds && float.IsFinite(ChaseCycleSeconds)))
            throw new JsonException("A chase must raise dust for a part of its cycle.");
    }
}

/// <summary>What the blows do to a fighter.</summary>
public sealed record MeleeReactions : IJsonOnDeserialized
{
    public required float StaggerSeconds { get; init; }
    public required float StaggerPushSpeed { get; init; }
    public required float StaggerPushSeconds { get; init; }
    public required float GuardPushSpeed { get; init; }
    public required float GuardPushSeconds { get; init; }

    public required float LaunchSpeed { get; init; }
    public required float LaunchUpSeconds { get; init; }
    public required float LaunchForwardSeconds { get; init; }

    /// <summary>A fighter launched down falls with this first speed and this gravity, down to the ground.</summary>
    public required float FallSpeed { get; init; }
    public required float FallGravity { get; init; }

    /// <summary>Then it bounces.</summary>
    public required IReadOnlyList<MeleeBounce> Bounces { get; init; }

    /// <summary>Then it stays on the ground.</summary>
    public required float LieSeconds { get; init; }

    /// <summary>Nothing but a chase or a chain can hit a fighter that gets up.</summary>
    public required float GetUpSeconds { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        MeleeCheck.Positive(StaggerSeconds, LaunchSpeed, LaunchUpSeconds, LaunchForwardSeconds, FallSpeed, GetUpSeconds);
        MeleeCheck.NotNegative(StaggerPushSpeed, StaggerPushSeconds, GuardPushSpeed, GuardPushSeconds, FallGravity, LieSeconds);
    }
}

/// <summary>A bounce on the ground, from its first speed up to the way back down.</summary>
public sealed record MeleeBounce : IJsonOnDeserialized
{
    public required float Speed { get; init; }
    public required float Gravity { get; init; }

    [JsonIgnore]
    public float Seconds => 2 * Speed / Gravity;

    void IJsonOnDeserialized.OnDeserialized() => MeleeCheck.Positive(Speed, Gravity);
}

/// <summary>The counter of the attacks given in a chain.</summary>
public sealed record MeleeCombo : IJsonOnDeserialized
{
    /// <summary>The counter after the first attack given in a chain.</summary>
    public required int First { get; init; }
    public required int Maximum { get; init; }

    /// <summary>The counter goes back to 0 after this time out of a chain.</summary>
    public required float Seconds { get; init; }

    /// <summary>The dizziness each counted attack adds, for the end of the reaction.</summary>
    public required float DizzySeconds { get; init; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        MeleeCheck.Positive(First, Seconds);
        MeleeCheck.NotNegative(DizzySeconds);
        if (Maximum < First)
            throw new JsonException("The maximum of the combo counter is under its first value.");
    }
}

internal static class MeleeCheck
{
    public static void Positive(params ReadOnlySpan<float> values)
    {
        foreach (float value in values)
        {
            if (!float.IsFinite(value) || value <= 0)
                throw new JsonException($"{value} is not a valid melee value: it must be above 0.");
        }
    }

    public static void NotNegative(params ReadOnlySpan<float> values)
    {
        foreach (float value in values)
        {
            if (!float.IsFinite(value) || value < 0)
                throw new JsonException($"{value} is not a valid melee value: it must not be negative.");
        }
    }
}
