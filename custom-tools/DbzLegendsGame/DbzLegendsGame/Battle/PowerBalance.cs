using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>POWER BALANCE, the gauge the two teams share: above 0 it favours team 1, under 0 team 2.</summary>
public sealed class PowerBalance
{
    private readonly BattleRules _rules;

    public PowerBalance(BattleRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        _rules = rules;
    }

    public float Value { get; private set; }

    /// <summary>The part of the gauge that belongs to team 1, from 0 to 1.</summary>
    public float Team1Part => (Value + _rules.BalanceLimit) / (2 * _rules.BalanceLimit);

    /// <summary>The team that filled the gauge.</summary>
    public BattleSide? Winner => Math.Abs(Value) < _rules.BalanceLimit ? null : Favoured;

    /// <summary>The team the gauge helps; team 1 when it is exactly in the middle.</summary>
    public BattleSide Favoured => Value >= 0 ? BattleSide.Team1 : BattleSide.Team2;

    /// <summary>Adds what a fighter gives to its team. A full gauge does not move any more.</summary>
    /// <param name="standing">The fighters its team still has.</param>
    /// <param name="opponents">The fighters the other team still has.</param>
    public void Add(BattleSide side, float amount, int standing, int opponents)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (Winner is not null)
            return;
        float contribution = amount * Factor(standing, opponents);
        Value = Math.Clamp(Value + (side == BattleSide.Team1 ? contribution : -contribution), -_rules.BalanceLimit, _rules.BalanceLimit);
    }

    public void Reset() => Value = 0;

    private float Factor(int standing, int opponents) => (standing, opponents) switch
    {
        (1, 3) => _rules.OneAgainstThreeFactor,
        (2, 3) => _rules.TwoAgainstThreeFactor,
        (1, 2) => _rules.OneAgainstTwoFactor,
        _ => 1,
    };
}
