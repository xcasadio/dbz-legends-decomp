namespace DbzLegendsGame.Battle;

/// <summary>The values of the rules of a battle, in seconds and in world units.</summary>
public sealed record BattleRules
{
    public required float MaximumHealth { get; init; }

    /// <summary>The start places of each team, in the order of its seats.</summary>
    public required IReadOnlyList<BattlePlace> Team1Places { get; init; }
    public required IReadOnlyList<BattlePlace> Team2Places { get; init; }

    /// <summary>From START to the first order.</summary>
    public required float EnteringSeconds { get; init; }

    /// <summary>POWER BALANCE goes from minus this value, for team 2, to this value, for team 1.</summary>
    public required float BalanceLimit { get; init; }

    /// <summary>What multiplies the contributions of the team that has fewer fighters.</summary>
    public required float OneAgainstThreeFactor { get; init; }
    public required float TwoAgainstThreeFactor { get; init; }
    public required float OneAgainstTwoFactor { get; init; }

    /// <summary>From the K.-O. to the moment the fighter is gone and the battle goes on.</summary>
    public required float KnockOutSeconds { get; init; }

    /// <summary>Fighters that fall within this time of the first one leave with it.</summary>
    public required float SimultaneousKnockOutSeconds { get; init; }

    public required KnockOutEffect KnockOutEffect { get; init; }

    /// <summary>The time the screen takes to get out of the black when the battle opens.</summary>
    public required float StartFadeSeconds { get; init; }

    /// <summary>After the last K.-O., the time the screen takes to get black. The battle then gives its result.</summary>
    public required float EndFadeSeconds { get; init; }

    public required BattleMusicSettings Music { get; init; }
}

/// <summary>How a fighter disappears. The moments are counted from the K.-O.</summary>
public sealed record KnockOutEffect
{
    public required float BlinkStart { get; init; }
    public required float BlinkEnd { get; init; }

    /// <summary>How long the fighter stays hidden, then shown.</summary>
    public required float BlinkSeconds { get; init; }

    public required float BrightenStart { get; init; }

    /// <summary>What the colours of the fighter gain, where 1 is its own colours.</summary>
    public required float BrightenPerSecond { get; init; }

    public required float FlashStart { get; init; }

    /// <summary>When the white flash is the strongest.</summary>
    public required float FlashPeak { get; init; }

    /// <summary>The part of white at the peak. Above 1, the screen gets all white before the peak and stays so after it.</summary>
    public required float FlashStrength { get; init; }

    public required float FlashFadeSeconds { get; init; }
}

/// <summary>The music of the battles. A volume of 1 is the one of the fight: it is already in the files.</summary>
public sealed record BattleMusicSettings
{
    /// <summary>The battles draw one of the <see cref="SequenceCount"/> sequences that start here.</summary>
    public required int FirstSequence { get; init; }
    public required int SequenceCount { get; init; }

    public required float OpeningVolume { get; init; }

    /// <summary>To reach the volume of the fight, and to go silent at the end.</summary>
    public required float RampSeconds { get; init; }

    /// <summary>To go silent when a super attack starts.</summary>
    public required float SuperAttackFadeSeconds { get; init; }
}
