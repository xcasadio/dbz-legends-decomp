using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>Shows a fighter of a battle: its attacks and what the blows do to it, or else its flight.</summary>
public sealed class FighterCombatAnimator(AnimatedSpriteComponent sprite)
{
    private readonly FighterAnimator _animator = new(sprite);
    private int? _changes;
    private bool _hasLanded;

    /// <param name="aim">How high it aims its ki blasts.</param>
    public void Show(BattleFighters fighters, int seat, ShotHeight aim = ShotHeight.Level)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        FighterSnapshot fighter = fighters.StateOf(seat);
        bool isOnGround = fighters.IsOnGround(seat);
        bool isNew = _changes != fighter.Status.Changes;
        if (isNew)
            _hasLanded = false;
        _changes = fighter.Status.Changes;
        _hasLanded |= isOnGround;

        FighterFlight flight = fighters.FlightOf(seat);
        AttackProgress attack = fighters.AttackOf(seat);
        if (Choose(fighter, attack, _hasLanded, MathF.Abs(fighters.MotionOf(seat).Direction.Y), aim) is not { } animation)
        {
            _animator.Show(flight, isOnGround);
            return;
        }

        // A strike is shorter than the wait that follows it.
        string? next = fighter.Status is { Condition: FighterCondition.Able, Action: FighterAction.Strike } ? FighterAnimator.Idle(isOnGround) : null;
        _animator.Show(animation, next, isNew);
    }

    /// <summary>The animation of a fighter that does not only fly, or null.</summary>
    /// <param name="hasLanded">It touched the ground since the start of its reaction.</param>
    /// <param name="slope">The sine of the slope of its movement, up or down.</param>
    /// <param name="aim">How high it aims its ki blasts.</param>
    public static string? Choose(in FighterSnapshot fighter, AttackProgress attack, bool hasLanded, float slope, ShotHeight aim = ShotHeight.Level)
    {
        switch (fighter.Reaction)
        {
            case FighterReaction.Stagger: return FighterMeleeAnimationNames.Stagger;
            case FighterReaction.LaunchedUp: return FighterMeleeAnimationNames.LaunchedUp;
            case FighterReaction.LaunchedDown: return hasLanded ? FighterMeleeAnimationNames.Bounce : FighterMeleeAnimationNames.LaunchedDown;
            case FighterReaction.LaunchedAway: return FighterMeleeAnimationNames.LaunchedAway;
            case FighterReaction.Dizzy: return FighterAnimator.Exhausted;
            case FighterReaction.GettingUp: return FighterMeleeAnimationNames.GettingUp;
            case FighterReaction.KnockedOut: return FighterMeleeAnimationNames.KnockedOut;
        }

        if (attack.Phase == AttackPhase.Windup)
            return FighterAnimator.Back;
        string forward = slope > FighterAnimator.SteepSine ? FighterAnimator.ForwardSteep : FighterAnimator.Forward;
        if (attack.Phase == AttackPhase.Approach)
            return forward;
        return fighter.Status.Action switch
        {
            FighterAction.Strike => attack.IsSecondStrike ? FighterMeleeAnimationNames.SecondStrike : FighterMeleeAnimationNames.FirstStrike,
            FighterAction.LaunchUp => FighterMeleeAnimationNames.LaunchUp,
            FighterAction.LaunchDown => FighterMeleeAnimationNames.LaunchDown,
            FighterAction.LaunchForward => FighterMeleeAnimationNames.LaunchForward,
            FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise => FighterMeleeAnimationNames.Rush,
            FighterAction.Shoot => aim switch
            {
                ShotHeight.High => FighterMeleeAnimationNames.ShootHigh,
                ShotHeight.Low => FighterMeleeAnimationNames.ShootLow,
                _ => FighterMeleeAnimationNames.ShootLevel,
            },
            FighterAction.Guard => FighterMeleeAnimationNames.Guard,
            FighterAction.Chase or FighterAction.Escape => forward,
            _ => null,
        };
    }
}
