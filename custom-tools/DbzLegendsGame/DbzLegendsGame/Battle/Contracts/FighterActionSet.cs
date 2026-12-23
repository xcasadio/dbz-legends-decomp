namespace DbzLegendsGame.Battle.Contracts;

/// <summary>A set of actions, such as those a fighter may start now.</summary>
public readonly record struct FighterActionSet
{
    private readonly uint _bits;

    private FighterActionSet(uint bits) => _bits = bits;

    public static FighterActionSet Of(params ReadOnlySpan<FighterAction> actions)
    {
        uint bits = 0;
        foreach (FighterAction action in actions)
            bits |= 1u << (int)action;
        return new FighterActionSet(bits);
    }

    public bool Contains(FighterAction action) => (_bits & (1u << (int)action)) != 0;
}
