namespace DbzLegendsGame.Battle;

/// <summary>What a fighter can be asked to do, by a player or by the game. The attacks have the name of the input of a
/// player.</summary>
public enum FighterAction
{
    Stay,
    Forward,
    Back,
    Guard,
    Charge,
    Dash,
    Strike,

    /// <summary>Held to load the shot, it leaves when the action ends.</summary>
    Shoot,

    /// <summary>The attacks that throw the opponent.</summary>
    LaunchUp,
    LaunchDown,
    LaunchForward,

    /// <summary>The attacks that follow another one.</summary>
    RushForward,
    RushClockwise,
    RushCounterclockwise,

    /// <summary>Flies after the opponent a launch has thrown.</summary>
    Chase,
}

/// <summary>What prevents a fighter from acting.</summary>
public enum FighterCondition
{
    Able,
    Exhausted,
    HitByStrike,
    HitByShot,
    HitByLaunch,
    HitByRush,
    GettingUp,
    Defeated,
}

/// <summary>What a fighter is doing.</summary>
/// <param name="Changes">Grows each time the fighter starts an action or gets a condition, even the same as before.</param>
/// <param name="IsCombo">The attack follows another one that hit.</param>
public readonly record struct FighterStatus(FighterAction Action, FighterCondition Condition, int Changes, bool IsCombo = false)
{
    public bool IsLaunching => Condition == FighterCondition.Able && Action is FighterAction.LaunchUp or FighterAction.LaunchDown or FighterAction.LaunchForward;

    public bool IsRushing => Condition == FighterCondition.Able && Action is FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise;

    public bool IsAttacking => IsLaunching || IsRushing
                               || (Condition == FighterCondition.Able && Action is FighterAction.Strike or FighterAction.Shoot or FighterAction.Chase);
}

/// <summary>What a fighter driven by the game knows when an update starts.</summary>
public readonly record struct FighterAiSituation
{
    public required FighterStatus Self { get; init; }
    public required FighterStatus Target { get; init; }

    /// <summary>Tells the targets apart.</summary>
    public int TargetId { get; init; }
    public bool IsTargetPlayer { get; init; }

    /// <summary>The fighter is the active one of its team.</summary>
    public bool IsActive { get; init; }

    public required float Distance { get; init; }
    public float HeightGap { get; init; }
    public required float Ki { get; init; }
    public bool HasAura { get; init; }

    /// <summary>The attack of the fighter hit, and another one can follow now.</summary>
    public bool CanFollowUp { get; init; }
    public int ComboLength { get; init; }
}

/// <summary>What the game asks one of its fighters for one update.</summary>
/// <param name="Action">What to do; it stays the same as long as the fighter must go on.</param>
/// <param name="IsNew">The action was chosen in this update, also when it is the same as before.</param>
/// <param name="Aura">Lights the aura or puts it out; null leaves it as it is.</param>
/// <param name="Dash">The side of the dash, when the action is one.</param>
public readonly record struct FighterIntent(FighterAction Action, bool IsNew = false, bool? Aura = null, DashSide? Dash = null);
