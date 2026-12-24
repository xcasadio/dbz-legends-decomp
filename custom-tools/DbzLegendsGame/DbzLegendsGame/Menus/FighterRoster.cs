namespace DbzLegendsGame.Menus;

/// <summary>Every fighter of the game. Those a player can choose come first, in the order of the choice.</summary>
public sealed record FighterRoster
{
    public required IReadOnlyList<FighterRosterEntry> Fighters { get; init; }

    /// <summary>The numbers of the fighters a player can choose, in their order.</summary>
    public IReadOnlyList<int> SelectableNumbers()
        => Fighters.Where(fighter => fighter.IsSelectable).Select(fighter => fighter.Number).ToArray();

    /// <summary>The sprite of a fighter in the choice of the teams.</summary>
    /// <exception cref="KeyNotFoundException">No fighter of this number can be chosen.</exception>
    public string PortraitOf(int number)
        => Fighters.FirstOrDefault(fighter => fighter.Number == number)?.Portrait
           ?? throw new KeyNotFoundException($"The fighter {number} has no portrait in the choice of the teams.");
}

public sealed record FighterRosterEntry
{
    /// <summary>The number of the fighter, 1 to 38.</summary>
    public required int Number { get; init; }

    /// <summary>False for the fighters the VS mode of the game does not offer.</summary>
    public required bool IsSelectable { get; init; }

    /// <summary>The sprite of the choice of the teams; null for a fighter no player can choose.</summary>
    public string? Portrait { get; init; }
}
