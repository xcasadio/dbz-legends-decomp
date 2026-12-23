namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The six places of a battle. A fighter is named by its seat: 0 to 2 for team 1, 3 to 5 for team 2.</summary>
public static class BattleSeats
{
    public const int Count = 6;
    public const int TeamSize = 3;

    /// <summary>The team of a seat, 0 or 1.</summary>
    public static int TeamOf(int seat)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seat);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(seat, Count);
        return seat / TeamSize;
    }
}
