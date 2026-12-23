namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What a source of orders knows when an update starts.</summary>
public readonly record struct FighterView
{
    public required FighterSnapshot Self { get; init; }
    public required FighterSnapshot Opponent { get; init; }

    /// <summary>What the fighter may start now, the attacks that can follow the current one included.</summary>
    public FighterActionSet Allowed { get; init; }
    public IncomingAttack? Incoming { get; init; }
}
