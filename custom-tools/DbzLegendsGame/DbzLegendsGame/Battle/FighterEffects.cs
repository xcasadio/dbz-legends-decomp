using CasaEngine.Framework.Assets.Animations;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

public enum FighterEffectKind
{
    /// <summary>The smoke of the blows of a rush.</summary>
    AttackSmoke,

    /// <summary>The smoke of a fighter that falls on the ground.</summary>
    LaunchSmoke,
    Dust,
    SpeedLines,

    /// <summary>The aura grows for a moment.</summary>
    AuraPulse,
}

/// <summary>An effect that a fighter makes by what it does.</summary>
/// <param name="Position">The ground point of the fighter.</param>
/// <param name="Direction">Where the fighter goes; zero when it stays.</param>
public readonly record struct FighterEffect(FighterEffectKind Kind, int Seat, Vector3 Position, Vector3 Direction)
{
    /// <param name="pulseAura">Makes the aura of a seat pulse.</param>
    /// <param name="cameraRight">The right of the screen, in the world.</param>
    public void PlayOn(BattleEffects effects, Action<int> pulseAura, Vector3 cameraRight)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(pulseAura);
        switch (Kind)
        {
            case FighterEffectKind.AttackSmoke: effects.AttackSmoke(Position); break;
            case FighterEffectKind.LaunchSmoke: effects.LaunchSmoke(Position); break;
            case FighterEffectKind.Dust: effects.Dust(Position, Direction, cameraRight); break;
            case FighterEffectKind.SpeedLines: effects.SpeedLines(Position); break;
            case FighterEffectKind.AuraPulse: pulseAura(Seat); break;
        }
    }
}

/// <summary>
/// Tells when the fighters make smoke, dust and speed lines, pulse their aura and leave images behind them, from their
/// animations, from the events of the battle and from what they do.
/// </summary>
public sealed class FighterEffects : IGameplayEventListener, IDisposable
{
    private readonly BattleFighters _fighters;
    private readonly MeleeDust _dust;
    private readonly GameplayEventBus _events;
    private readonly Action<FighterEffect> _show;
    private readonly SortedList<int, Follower> _followers = [];

    /// <param name="show">Shows an effect; see <see cref="FighterEffect.PlayOn"/>.</param>
    public FighterEffects(BattleFighters fighters, MeleeDust dust, GameplayEventBus events, Action<FighterEffect> show)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        ArgumentNullException.ThrowIfNull(dust);
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(show);
        _fighters = fighters;
        _dust = dust;
        _events = events;
        _show = show;
        events.Register(this);
    }

    /// <summary>Follows a fighter and its animations.</summary>
    public void Add(int seat, AnimatedSpriteComponent sprite)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        EventHandler<AnimationEventAsset> listener = (_, animationEvent) => OnAnimationEvent(seat, animationEvent.EventName);
        _followers.Add(seat, new Follower(sprite, listener));
        sprite.AnimationEventTriggered += listener;
    }

    /// <summary>The fighter moves so fast now that it leaves images behind it: in a chase, and when it comes to counter.</summary>
    public bool LeavesImages(int seat)
        => _fighters.AttackOf(seat) is { IsCounter: true, Phase: AttackPhase.Approach }
           || _fighters.StateOf(seat).Status.Action == FighterAction.Chase;

    /// <summary>To call after the rules, with the same time.</summary>
    public void Update(float seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        foreach ((int seat, Follower follower) in _followers)
        {
            if (!_fighters.Fighter(seat).IsSuspended)
                Update(seat, follower, seconds);
        }
    }

    public void OnGameplayEvent(IGameplayEvent gameplayEvent)
    {
        switch (gameplayEvent)
        {
            case AttackStarted { Attack: not (FighterAction.Chase or FighterAction.Shoot) } attack when _followers.TryGetValue(attack.Fighter, out Follower? follower):
                follower.HasSpeedLines = false;
                Show(FighterEffectKind.AuraPulse, attack.Fighter);
                break;
            // The clockwise rush, which lifts its opponent, makes none.
            case HitLanded { Attack: FighterAction.RushForward or FighterAction.RushCounterclockwise } hit
                when _followers.ContainsKey(hit.Attacker) && _fighters.IsOnGround(hit.Attacker):
                Show(FighterEffectKind.AttackSmoke, hit.Attacker);
                break;
            case HitGuarded hit when _followers.TryGetValue(hit.Target, out Follower? follower):
                follower.Restart();
                break;
        }
    }

    public void Dispose()
    {
        _events.Unregister(this);
        foreach (Follower follower in _followers.Values)
            follower.Sprite.AnimationEventTriggered -= follower.Listener;
        _followers.Clear();
    }

    private void Update(int seat, Follower follower, float seconds)
    {
        FighterStatus status = _fighters.StateOf(seat).Status;
        if (follower.Changes != status.Changes)
        {
            follower.Changes = status.Changes;
            follower.Restart();
        }

        // A called teammate comes at once to the place of its launch: the lines start there.
        if (!follower.HasSpeedLines && _fighters.AttackOf(seat) is { IsAssist: true, HasJoined: true })
        {
            follower.HasSpeedLines = true;
            Show(FighterEffectKind.SpeedLines, seat);
        }

        // The flight raises its dust with its animations.
        if (status.Action == FighterAction.Chase)
            RaiseDust(seat, follower, _dust.ChaseSeconds, _dust.ChaseCycleSeconds, seconds);
        else if (status.Action == FighterAction.Guard && _fighters.MotionOf(seat).Speed > 0)
            RaiseDust(seat, follower, _fighters.Settings.Reactions.GuardPushSeconds, null, seconds);
    }

    /// <summary>Raises the dust due in this update, on the ground.</summary>
    /// <param name="length">How long the fighter raises dust.</param>
    /// <param name="cycle">When it starts again, or null.</param>
    private void RaiseDust(int seat, Follower follower, float length, float? cycle, float seconds)
    {
        int perCycle = Math.Max((int)MathF.Round(length / _dust.SpacingSeconds), 1);
        follower.Time += seconds;
        while (cycle is not null || follower.Clouds < perCycle)
        {
            float next = follower.Clouds / perCycle * (cycle ?? 0) + follower.Clouds % perCycle * _dust.SpacingSeconds;
            if (next >= follower.Time - CombatState.Rounding)
                return;
            follower.Clouds++;
            if (_fighters.IsOnGround(seat))
                Show(FighterEffectKind.Dust, seat);
        }
    }

    private void OnAnimationEvent(int seat, string name)
    {
        if (name == FighterAnimationEvents.Smoke)
            Show(FighterEffectKind.LaunchSmoke, seat);
        else if (name == FighterAnimationEvents.Dust && RaisesFlightDust(seat))
            Show(FighterEffectKind.Dust, seat);
    }

    /// <summary>The attacks and the escape use the animations of the flight too, without its dust. A dash has some when it
    /// follows a flight.</summary>
    private bool RaisesFlightDust(int seat)
    {
        bool isFlying = _fighters.StateOf(seat).Status.Action switch
        {
            FighterAction.Forward or FighterAction.Back => true,
            FighterAction.Dash => _fighters.FlightOf(seat).PreviousState is FlightState.Forward or FlightState.Back,
            _ => false,
        };
        return isFlying && _fighters.IsOnGround(seat) && MathF.Abs(_fighters.MotionOf(seat).Direction.Y) <= FighterAnimator.SteepSine;
    }

    private void Show(FighterEffectKind kind, int seat)
    {
        Vector3 position = _fighters.StateOf(seat).Position;
        // The smoke of a fall stays on the ground while the fighter bounces.
        if (kind == FighterEffectKind.LaunchSmoke)
            position.Y = 0;
        _show(new FighterEffect(kind, seat, position, _fighters.MotionOf(seat).Direction));
    }

    private sealed class Follower(AnimatedSpriteComponent sprite, EventHandler<AnimationEventAsset> listener)
    {
        public AnimatedSpriteComponent Sprite => sprite;
        public EventHandler<AnimationEventAsset> Listener => listener;

        public int? Changes { get; set; }
        public bool HasSpeedLines { get; set; }

        /// <summary>Since when the fighter raises dust, and how many clouds it raised.</summary>
        public float Time { get; set; }
        public int Clouds { get; set; }

        public void Restart() => (Time, Clouds) = (0, 0);
    }
}
