using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Rendering.ScreenEffects;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>
/// How a defeated fighter disappears (0x80056C64): it blinks with its shadow, and the screen flashes in white. The battle opens
/// from black (0x80062454) and goes back to it after the last K.-O. (0x80029200). What follows a K.-O. only depends on the time
/// of the phase, so a pause stops it and the length of the frames does not matter.
/// </summary>
/// <param name="screen">What draws over the whole screen; null for a game without a display.</param>
public sealed class KnockOutLook(BattleRules rules, ScreenEffectService? screen) : IDisposable
{
    private readonly KnockOutEffect _effect = rules.KnockOutEffect;
    private bool _isCovering;
    private float _openingSeconds;

    /// <summary>Makes the screen black, before the first image of the battle. The updates light it.</summary>
    public void Open()
    {
        _openingSeconds = 0;
        Cover(1, SpriteBlendMode.Subtractive);
    }

    /// <summary>Whether the fighter is drawn, this many seconds after the K.-O.</summary>
    public bool IsShown(float seconds)
    {
        if (seconds < _effect.BlinkStart)
            return true;
        return seconds < _effect.BlinkEnd && (int)((seconds - _effect.BlinkStart) / _effect.BlinkSeconds) % 2 == 1;
    }

    /// <summary>The part of white added to the screen, this many seconds after the K.-O.</summary>
    public float FlashAt(float seconds)
    {
        float part = seconds < _effect.FlashPeak
            ? (seconds - _effect.FlashStart) / (_effect.FlashPeak - _effect.FlashStart)
            : 1 - (seconds - _effect.FlashPeak) / _effect.FlashFadeSeconds;
        return Math.Clamp(part * _effect.FlashStrength, 0, 1);
    }

    /// <summary>The part of the light taken from the screen, this many seconds after the end of the last K.-O.</summary>
    public float DarknessAt(float seconds) => Math.Clamp(seconds / rules.EndFadeSeconds, 0, 1);

    /// <param name="seconds">The time since the last update: the opening goes on when the players start early.</param>
    /// <param name="show">Draws the fighter of a seat and its shadow, or hides them.</param>
    public void Update(BattleFlow battle, float seconds, Action<int, bool> show)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(show);
        _openingSeconds += seconds;
        bool isKnockOut = battle.Phase == BattlePhase.KnockOut;
        if (isKnockOut)
        {
            for (int seat = 0; seat < BattleSeats.Count; seat++)
            {
                if (battle.IsLeaving(seat))
                    show(seat, IsShown(battle.PhaseSeconds));
            }
        }

        if (battle.Phase == BattlePhase.Finished)
            Cover(DarknessAt(battle.PhaseSeconds), SpriteBlendMode.Subtractive);
        else if (_openingSeconds < rules.StartFadeSeconds)
            Cover(1 - _openingSeconds / rules.StartFadeSeconds, SpriteBlendMode.Subtractive);
        else
            Cover(isKnockOut ? FlashAt(battle.PhaseSeconds) : 0, SpriteBlendMode.Additive);
    }

    public void Dispose() => screen?.Clear();

    private void Cover(float strength, SpriteBlendMode blend)
    {
        if (strength > 0)
        {
            byte level = (byte)MathF.Round(strength * byte.MaxValue);
            screen?.SetOverlay(level, level, level, blend);
        }
        else if (_isCovering)
        {
            screen?.Clear();
        }

        _isCovering = strength > 0;
    }
}
