namespace DbzLegendsGame.Battle.Contracts;

/// <summary>
/// What a player, or another source of orders, asks a fighter for one update. These are intentions, not buttons. The fight
/// can refuse them, and does not keep them for later.
/// </summary>
public readonly record struct FighterOrders
{
    public static readonly FighterOrders None = default;

    /// <summary>Moves, dashes, the charge and the aura as a player asks for them.</summary>
    public FlightOrders Flight { get; init; }

    /// <summary>Lights the aura or puts it out, for a source that does not use buttons; null leaves it as it is.</summary>
    public bool? Aura { get; init; }

    /// <summary>The attack asked for in this update: a strike, a launch, a rush or a chase. The fight decides if it can start
    /// or follow the current one.</summary>
    public FighterAction? Attack { get; init; }

    /// <summary>The guard is held.</summary>
    public bool Guard { get; init; }

    /// <summary>The shot is held. It leaves when this becomes false.</summary>
    public bool Shoot { get; init; }

    /// <summary>The launch the fighter wants to counter; the counter fails when another one arrives.</summary>
    public FighterAction? Counter { get; init; }
    public bool Escape { get; init; }
    public bool CallAssist { get; init; }
}
