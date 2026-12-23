namespace DbzLegendsGame.Battle;

/// <summary>The flight values of every fighter.</summary>
public sealed record FighterFlightTable
{
    public required IReadOnlyList<FighterFlightStats> Fighters { get; init; }

    /// <param name="number">The number of the fighter, 1 to 38.</param>
    /// <exception cref="KeyNotFoundException">No fighter has this number.</exception>
    public FighterFlightStats Of(int number)
        => Fighters.FirstOrDefault(fighter => fighter.Number == number)
           ?? throw new KeyNotFoundException($"No flight values for the fighter {number}.");
}

/// <summary>The flight values of one fighter, in world units per second and in ki per second.</summary>
public sealed record FighterFlightStats
{
    public required int Number { get; init; }
    public required float ForwardSpeed { get; init; }
    public required float BackSpeed { get; init; }
    public required float AuraKiPerSecond { get; init; }
}
