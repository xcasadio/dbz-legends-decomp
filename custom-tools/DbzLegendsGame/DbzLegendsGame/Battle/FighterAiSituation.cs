using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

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

    /// <summary>The fight accepts an order to go forward now.</summary>
    public bool CanGoForward { get; init; }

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
