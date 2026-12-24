using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Menus;

/// <summary>Makes the configuration of a battle from what the players chose in the VS menus.</summary>
public static class VsBattle
{
    /// <summary>The places of both teams, one team after the other.</summary>
    public const int PlaceCount = 2 * BattleConfiguration.MaximumTeamSize;

    /// <param name="places">The number of the fighter of each place, 0 for an empty one.</param>
    /// <param name="random">Draws the arena: every arena has the same chance.</param>
    /// <exception cref="ArgumentException">A battle cannot start with these teams.</exception>
    public static BattleConfiguration Create(VsMode mode, IReadOnlyList<int> places, BattleDifficulty difficulty, Random random)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(random);
        if (places.Count != PlaceCount)
            throw new ArgumentException($"There are {places.Count} places instead of {PlaceCount}.", nameof(places));

        BattleTeam Team(BattleSide side) => new(mode.ControllerOf(side),
            places.Skip((int)side * BattleConfiguration.MaximumTeamSize).Take(BattleConfiguration.MaximumTeamSize).Where(fighter => fighter != 0).ToArray());

        return BattleConfiguration.Create(
            Team(BattleSide.Team1), Team(BattleSide.Team2), random.Next(1, BattleConfiguration.ArenaCount + 1), difficulty);
    }
}
