using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What everyone can see of a fighter.</summary>
public readonly record struct FighterSnapshot
{
    public required int Seat { get; init; }

    /// <summary>The place on the ground under the fighter, plus its height, y up.</summary>
    public required Vector3 Position { get; init; }
    public required FighterStatus Status { get; init; }
    public FighterReaction Reaction { get; init; }
    public required float Ki { get; init; }
    public bool HasAura { get; init; }
    public required float Health { get; init; }

    /// <summary>The counter of the attacks it chained, 0 out of a chain.</summary>
    public int Combo { get; init; }

    /// <summary>The seat of the opponent it faces.</summary>
    public required int Target { get; init; }
}
