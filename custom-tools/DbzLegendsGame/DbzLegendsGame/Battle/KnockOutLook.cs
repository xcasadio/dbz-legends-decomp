using CasaEngine.Framework.Rendering.Depth;
using CasaEngine.Framework.Rendering.ScreenEffects;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>
/// How a defeated fighter disappears (0x80056C64): it blinks with its shadow, and the screen flashes in white. It only depends on
/// the time since the K.-O., so a pause stops it and the length of the frames does not matter.
/// </summary>
/// <param name="screen">What draws over the whole screen; null for a game without a display.</param>
public sealed class KnockOutLook(KnockOutEffect effect, ScreenEffectService? screen) : IDisposable
{
    private bool _isFlashing;

    /// <summary>Whether the fighter is drawn, this many seconds after the K.-O.</summary>
    public bool IsShown(float seconds)
    {
        if (seconds < effect.BlinkStart)
            return true;
        return seconds < effect.BlinkEnd && (int)((seconds - effect.BlinkStart) / effect.BlinkSeconds) % 2 == 1;
    }

    /// <summary>The part of white added to the screen, this many seconds after the K.-O.</summary>
    public float FlashAt(float seconds)
    {
        float part = seconds < effect.FlashPeak
            ? (seconds - effect.FlashStart) / (effect.FlashPeak - effect.FlashStart)
            : 1 - (seconds - effect.FlashPeak) / effect.FlashFadeSeconds;
        return Math.Clamp(part, 0, 1) * effect.FlashStrength;
    }

    /// <param name="show">Draws the fighter of a seat and its shadow, or hides them.</param>
    public void Update(BattleFlow battle, Action<int, bool> show)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(show);
        bool isKnockOut = battle.Phase == BattlePhase.KnockOut;
        if (isKnockOut)
        {
            for (int seat = 0; seat < BattleSeats.Count; seat++)
            {
                if (battle.IsLeaving(seat))
                    show(seat, IsShown(battle.PhaseSeconds));
            }
        }

        Flash(isKnockOut ? FlashAt(battle.PhaseSeconds) : 0);
    }

    public void Dispose() => Flash(0);

    private void Flash(float white)
    {
        if (white > 0)
        {
            byte level = (byte)MathF.Round(white * byte.MaxValue);
            screen?.SetOverlay(level, level, level, SpriteBlendMode.Additive);
        }
        else if (_isFlashing)
        {
            screen?.Clear();
        }

        _isFlashing = white > 0;
    }
}
