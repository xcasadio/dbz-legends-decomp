namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The health of a fighter. No blow lowers it: only the end of a super attack does.</summary>
public sealed class FighterHealth
{
    public FighterHealth(float maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
        Maximum = maximum;
        Current = maximum;
    }

    /// <summary>The health reached 0. Raised once.</summary>
    public event Action? KnockedOut;

    public float Maximum { get; }

    public float Current { get; private set; }

    public bool IsKnockedOut => Current <= 0;

    public void Drain(float amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (IsKnockedOut)
            return;

        Current = Math.Max(Current - amount, 0);
        if (IsKnockedOut)
            KnockedOut?.Invoke();
    }
}
