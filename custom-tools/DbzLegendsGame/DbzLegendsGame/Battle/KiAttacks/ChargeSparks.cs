using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The sparks around one fighter that charges, one after the other. Their number does not depend on how the time is cut.</summary>
public sealed class ChargeSparks
{
    private readonly BattleEffects _effects;
    private readonly float _seconds;
    private float _chargeSeconds;
    private int _count;

    public ChargeSparks(BattleEffects effects, BattleEffectSettings settings)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(settings);
        _effects = effects;
        _seconds = settings.ChargeSparkSeconds;
    }

    /// <param name="ground">The ground point of the fighter.</param>
    public void Update(bool isCharging, Vector3 ground, float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!isCharging)
        {
            _chargeSeconds = 0;
            _count = 0;
            return;
        }

        // The first one comes with the charge.
        while (_count * _seconds <= _chargeSeconds)
            _effects.ChargeSpark(_count++, ground);
        _chargeSeconds += seconds;
    }
}
