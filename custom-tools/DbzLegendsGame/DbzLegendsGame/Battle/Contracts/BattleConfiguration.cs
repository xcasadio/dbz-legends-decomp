namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What the menus decide before a battle. Its kind (two players, against the AI, AI only) follows from the two
/// controllers.</summary>
/// <param name="Arena">The number of the arena, from 1.</param>
public sealed record BattleConfiguration(BattleTeam Team1, BattleTeam Team2, int Arena, BattleDifficulty Difficulty)
{
    public const int MaximumTeamSize = 3;
    public const int CharacterCount = 38;
    public const int ArenaCount = 8;

    /// <summary>Checks the values and keeps its own copy of the teams.</summary>
    /// <exception cref="ArgumentException">A battle cannot start with these values; the message names the wrong one.</exception>
    public static BattleConfiguration Create(BattleTeam team1, BattleTeam team2, int arena, BattleDifficulty difficulty)
    {
        BattleTeam first = Check(team1, nameof(team1));
        BattleTeam second = Check(team2, nameof(team2));
        int[] twice = first.Fighters.Concat(second.Fighters).GroupBy(fighter => fighter).Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        if (twice.Length > 0)
            throw new ArgumentException($"The character {twice[0]} is in the battle more than once.");
        if (first.Controller != BattleController.Ai && first.Controller == second.Controller)
            throw new ArgumentException($"{first.Controller} directs both teams.");
        if (arena is < 1 or > ArenaCount)
            throw new ArgumentException($"There is no arena {arena}: they go from 1 to {ArenaCount}.", nameof(arena));
        if (!Enum.IsDefined(difficulty))
            throw new ArgumentException($"There is no difficulty {difficulty}.", nameof(difficulty));
        return new BattleConfiguration(first, second, arena, difficulty);
    }

    public BattleTeam TeamOf(BattleSide side) => side == BattleSide.Team1 ? Team1 : Team2;

    private static BattleTeam Check(BattleTeam team, string name)
    {
        ArgumentNullException.ThrowIfNull(team, name);
        ArgumentNullException.ThrowIfNull(team.Fighters, name);
        if (team.Fighters.Count is < 1 or > MaximumTeamSize)
            throw new ArgumentException($"'{name}' has {team.Fighters.Count} fighters: a team has 1 to {MaximumTeamSize}.", name);
        if (!Enum.IsDefined(team.Controller))
            throw new ArgumentException($"'{name}' has no controller {team.Controller}.", name);
        foreach (int fighter in team.Fighters)
        {
            if (fighter is < 1 or > CharacterCount)
                throw new ArgumentException($"'{name}' has no character {fighter}: they go from 1 to {CharacterCount}.", name);
        }

        return team with { Fighters = Array.AsReadOnly(team.Fighters.ToArray()) };
    }
}
