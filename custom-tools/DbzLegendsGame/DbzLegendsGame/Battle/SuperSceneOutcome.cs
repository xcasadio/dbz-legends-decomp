using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>What a super attack does to the battle, the same whether its scene was seen, skipped or missing.</summary>
/// <param name="attackerCharacter">The number of the character that attacks.</param>
/// <param name="seats">The seats in play, knocked out fighters included.</param>
public sealed class SuperSceneOutcome(
    SuperSceneTable table, SuperScene scene, int attackerCharacter, int attacker, int target, IReadOnlyList<int> seats)
{
    private bool _isApplied;

    /// <summary>The health the target loses, if it has as much.</summary>
    public int Damage => scene.Damage + table.Bonuses
        .Where(bonus => bonus.Scene == scene.Number && bonus.Character == attackerCharacter)
        .Sum(bonus => bonus.Damage);

    /// <summary>Applies it once: the next calls do nothing.</summary>
    /// <returns>Whether this call applied it.</returns>
    public bool Apply(IBattleFighters fighters)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        if (_isApplied)
            return false;

        _isApplied = true;
        fighters.HealthOf(target).Drain(Damage);
        PlaceTeam(fighters, attacker, table.AttackerPlaces);
        PlaceTeam(fighters, target, table.TargetPlaces);
        return true;
    }

    /// <summary>The leader takes the first place, and its teammates the next ones in the order of their seats. A knocked out
    /// fighter keeps its place empty.</summary>
    private void PlaceTeam(IBattleFighters fighters, int leader, IReadOnlyList<SuperScenePlace> places)
    {
        int team = BattleSeats.TeamOf(leader);
        int[] members = [leader, .. seats.Where(seat => seat != leader && BattleSeats.TeamOf(seat) == team).Order()];
        for (int i = 0; i < members.Length; i++)
        {
            if (fighters.HealthOf(members[i]).IsKnockedOut)
                continue;

            fighters.RefillKi(members[i]);
            fighters.Place(members[i], places[i].ToVector3());
        }
    }
}
