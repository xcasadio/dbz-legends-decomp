namespace DbzLegendsGame.Battle.Contracts;

/// <summary>Who drives a fighter: a pad, the game or nobody. It can change during a fight.</summary>
public interface IFighterOrderSource
{
    /// <summary>The orders for the next <paramref name="seconds"/>. Called once per update of the fighter, never while it is
    /// suspended.</summary>
    FighterOrders Read(in FighterView view, float seconds);
}
