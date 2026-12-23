using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>What a fighter brings to a battle.</summary>
public sealed record FighterSetup
{
    public required FighterFlightStats Flight { get; init; }
    public required FighterMeleeStats Melee { get; init; }
    public required IFighterBody Body { get; init; }
    public required IFighterOrderSource Orders { get; init; }

    /// <summary>The seat of the first opponent.</summary>
    public required int Target { get; init; }
    public required float Health { get; init; }

    /// <summary>The horizontal direction the fighter first looks to.</summary>
    public required Vector3 Facing { get; init; }
    public IKiBlastVolley? Volley { get; init; }
}
