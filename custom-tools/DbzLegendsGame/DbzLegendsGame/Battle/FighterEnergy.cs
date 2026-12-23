namespace DbzLegendsGame.Battle;

/// <summary>
/// The ki of a fighter, with what spends it and what gives it back: the aura, the charge and the exhaustion. The result does
/// not depend on how the time is cut.
/// </summary>
public sealed class FighterEnergy
{
    private readonly BattleFlightSettings _settings;
    private readonly float _auraKiPerSecond;
    private float _exhaustionLeft;

    public FighterEnergy(BattleFlightSettings settings, FighterFlightStats stats)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(stats);
        _settings = settings;
        _auraKiPerSecond = stats.AuraKiPerSecond;
        Ki = settings.StartKi;
    }

    public float Ki { get; private set; }

    public bool HasAura { get; private set; }

    /// <summary>The fighter cannot act.</summary>
    public bool IsExhausted => _exhaustionLeft > 0;

    /// <summary>Lights the aura or puts it out. An exhausted fighter has none.</summary>
    public void SetAura(bool lit) => HasAura = lit && !IsExhausted;

    /// <summary>Sets the ki, within its limits.</summary>
    public void SetKi(float ki) => Ki = Math.Clamp(ki, 0, _settings.MaximumKi);

    /// <summary>Spends or gives back the ki of <paramref name="seconds"/>.</summary>
    /// <param name="isCharging">The fighter charges its ki. The aura prevents it.</param>
    public void Update(float seconds, bool isCharging)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!IsExhausted)
        {
            if (HasAura)
                seconds = Burn(seconds);
            else if (isCharging)
                SetKi(Ki + _settings.ChargeKiPerSecond * seconds);

            if (Ki < _settings.ExhaustionKi)
                BecomeExhausted();
        }

        if (IsExhausted)
            Recover(seconds);
    }

    /// <summary>Returns the time left after the end of the ki.</summary>
    private float Burn(float seconds)
    {
        float secondsLeft = (Ki - _settings.ExhaustionKi) / _auraKiPerSecond;
        if (seconds <= secondsLeft)
        {
            Ki -= _auraKiPerSecond * seconds;
            return 0;
        }

        Ki = Math.Min(Ki, _settings.ExhaustionKi);
        BecomeExhausted();
        return seconds - Math.Max(secondsLeft, 0);
    }

    private void BecomeExhausted()
    {
        HasAura = false;
        _exhaustionLeft = _settings.ExhaustionSeconds;
    }

    private void Recover(float seconds)
    {
        _exhaustionLeft -= seconds;
        if (!IsExhausted)
            Ki = _settings.RecoveredKi;
    }
}
