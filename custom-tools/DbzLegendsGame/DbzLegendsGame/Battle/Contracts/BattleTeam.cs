namespace DbzLegendsGame.Battle.Contracts;

/// <summary>One team. <see cref="BattleConfiguration.Create"/> checks its content.</summary>
/// <param name="Fighters">The numbers of the characters, from 1, in the order of their places. There is no empty place.</param>
public sealed record BattleTeam(BattleController Controller, IReadOnlyList<int> Fighters)
{
    public bool Equals(BattleTeam? other)
        => other is not null && Controller == other.Controller && Fighters.SequenceEqual(other.Fighters);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Controller);
        foreach (int fighter in Fighters)
            hash.Add(fighter);
        return hash.ToHashCode();
    }
}
