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

    /// <param name="code">The code of an archive: two fighters can share one.</param>
    /// <returns>The first fighter that uses this archive.</returns>
    /// <exception cref="KeyNotFoundException">No fighter uses it.</exception>
    public FighterFlightStats Of(string code)
        => Fighters.FirstOrDefault(fighter => fighter.Code == code)
           ?? throw new KeyNotFoundException($"No flight values for the archive '{code}'.");
}

/// <summary>The flight values of one fighter, in world units per second and in ki per second.</summary>
public sealed record FighterFlightStats
{
    public required int Number { get; init; }

    /// <summary>The code of the archive of the pictures, which starts the names of its animations.</summary>
    public string Code { get; init; } = "";
    public required float ForwardSpeed { get; init; }
    public required float BackSpeed { get; init; }
    public required float AuraKiPerSecond { get; init; }
}
