using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Chooses the animation of a fighter from what its flight does. The engine chooses the view from the camera.</summary>
public sealed class FighterAnimator
{
    // The ends of the names the converter gives the animations, after the code of the fighter.
    public const string IdleOnGround = "idle-ground";
    public const string IdleInAir = "idle-air";
    public const string ForwardStart = "forward-start";
    public const string Forward = "forward";
    public const string ForwardSteep = "forward-steep";
    public const string BackStart = "back-start";
    public const string Back = "back";
    public const string ChargeStart = "charge-start";
    public const string Charge = "charge";
    public const string Exhausted = "exhausted";

    // Beyond this slope, up or down, the fighter has a picture of its own.
    internal static readonly float SteepSine = MathF.Sin(MathHelper.PiOver4);

    private readonly AnimatedSpriteComponent _sprite;
    private readonly string _code;
    private string _shown = "";
    private string? _next;

    /// <exception cref="InvalidOperationException">The sprite has no directional animation named after a fighter.</exception>
    public FighterAnimator(AnimatedSpriteComponent sprite)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        _sprite = sprite;
        _code = CodeOf(sprite);
        _sprite.AnimationFinished += GoOn;
    }

    /// <summary>The code of the fighter a sprite shows, which starts the names of its animations.</summary>
    /// <exception cref="InvalidOperationException">The sprite has no directional animation named after a fighter.</exception>
    public static string CodeOf(AnimatedSpriteComponent sprite)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        string name = sprite.DirectionalAnimations.FirstOrDefault()?.DirectionalAnimation2dData.Name ?? "";
        int end = name.IndexOf('-');
        return end > 0 ? name[..end] : throw new InvalidOperationException($"The sprite '{sprite.Name}' shows no fighter.");
    }

    public void Show(FighterFlight flight, bool isOnGround)
    {
        ArgumentNullException.ThrowIfNull(flight);
        (string? start, string loop) = Choose(flight, isOnGround);
        if (loop == _shown)
            return;
        // Out of a steep flight the fighter already flies: no start.
        if (_shown == ForwardSteep && loop == Forward)
            start = null;
        _shown = loop;
        _next = start is null ? null : loop;
        Play(start ?? loop);
    }

    /// <summary>Shows something else than the flight.</summary>
    /// <param name="next">What follows an animation that ends, or null to stay on its last picture.</param>
    /// <param name="isNew">The fighter does it again: the animation starts again.</param>
    public void Show(string animation, string? next = null, bool isNew = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(animation);
        if (animation == _shown && !isNew)
            return;
        _shown = animation;
        _next = next;
        Play(animation);
    }

    /// <summary>The animation of a fighter that waits.</summary>
    public static string Idle(bool isOnGround) => isOnGround ? IdleOnGround : IdleInAir;

    /// <summary>The animation of a state, and the one that leads to it.</summary>
    public static (string? Start, string Loop) Choose(FighterFlight flight, bool isOnGround) => flight.State switch
    {
        FlightState.Forward when MathF.Abs(flight.Motion.Direction.Y) > SteepSine => (null, ForwardSteep),
        FlightState.Forward => (ForwardStart, Forward),
        // Only a fighter that leaves one of these states turns back first.
        FlightState.Back => (flight.PreviousState is FlightState.Dash or FlightState.Charge or FlightState.Exhausted ? BackStart : null, Back),
        FlightState.Dash => (null, Forward),
        FlightState.Charge => (ChargeStart, Charge),
        FlightState.Exhausted => (null, Exhausted),
        _ => (null, Idle(isOnGround)),
    };

    private void GoOn(object? sender, Animation2d animation)
    {
        if (_next is null)
            return;
        string next = _next;
        _next = null;
        Play(next);
    }

    private void Play(string animation)
    {
        if (!_sprite.SetCurrentAnimation($"{_code}-{animation}", forceReset: true))
            throw new InvalidOperationException($"The sprite '{_sprite.Name}' has no animation '{_code}-{animation}'.");
    }
}
