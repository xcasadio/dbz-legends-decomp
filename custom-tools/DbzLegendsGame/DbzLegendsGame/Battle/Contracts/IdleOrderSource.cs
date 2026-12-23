namespace DbzLegendsGame.Battle.Contracts;

/// <summary>Drives a fighter that does nothing.</summary>
public sealed class IdleOrderSource : IFighterOrderSource
{
    public static readonly IdleOrderSource Instance = new();

    private IdleOrderSource()
    {
    }

    public FighterOrders Read(in FighterView view, float seconds) => FighterOrders.None;
}
