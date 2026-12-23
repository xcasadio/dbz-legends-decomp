using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>What the fighter does because of a blow. It cannot act.</summary>
internal abstract class ReactionState : CombatState
{
    public override FighterAction Action => FighterAction.Stay;

    /// <summary>A blow that cannot reach a fighter in this state, unless it follows another one.</summary>
    public virtual bool IsProtected => false;

    public override void Enter(FighterCombat fighter)
    {
        fighter.Publish(new ReactionStarted(fighter.Time, fighter.Seat, Reaction));
    }

    public override void Exit(FighterCombat fighter) => fighter.Publish(new ReactionEnded(fighter.Time, fighter.Seat, Reaction));

    public override FighterActionSet Allowed(FighterCombat fighter)
    {
        bool canEscape = Condition is FighterCondition.HitByLaunch or FighterCondition.HitByRush;
        if (!canEscape)
            return Condition == FighterCondition.Dizzy ? FighterActionSet.Of(FighterAction.CallAssist) : default;
        return fighter.Ki >= fighter.Settings.ActionKi
            ? FighterActionSet.Of(FighterAction.CallAssist, FighterAction.Escape)
            : FighterActionSet.Of(FighterAction.CallAssist);
    }

    public override void Order(FighterCombat fighter, in FighterOrders orders) => fighter.TryStart(orders);
}

/// <summary>The fighter staggers and is pushed back. The blows of a rush push it as long as the rush lasts.</summary>
internal sealed class StaggerState(FighterCondition condition, Vector3 push, float pushSeconds) : ReactionState
{
    private Vector3 _push = push;
    private float _pushLeft = pushSeconds;
    private float _time;

    public override FighterCondition Condition => condition;
    public override FighterReaction Reaction => FighterReaction.Stagger;
    public override bool IsProtected => condition == FighterCondition.HitByRush;

    // A fighter hit by a ki blast can guard against the next ones.
    public override FighterActionSet Allowed(FighterCombat fighter)
        => condition == FighterCondition.HitByShot ? FighterActionSet.Of(FighterAction.Guard) : base.Allowed(fighter);

    /// <summary>Another blow of the same rush.</summary>
    public void Continue(Vector3 push, float pushSeconds)
    {
        _push = push;
        _pushLeft = Math.Max(_pushLeft, 0) + pushSeconds;
        _time = 0;
    }

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        if (_time >= fighter.Settings.Reactions.StaggerSeconds - Rounding)
        {
            fighter.EndReaction(canBeDizzy: condition == FighterCondition.HitByRush);
            return;
        }

        if (_pushLeft > 0)
            fighter.MoveBy(_push * Math.Min(_pushLeft, seconds), seconds);
        _pushLeft -= seconds;
        _time += seconds;
    }
}

/// <summary>The fighter is thrown. The limits of the stage only stop it; another fighter in the way staggers with it.</summary>
internal abstract class LaunchedState(int attacker) : ReactionState
{
    public override FighterCondition Condition => FighterCondition.HitByLaunch;

    /// <summary>Moves the fighter, unless something is in the way.</summary>
    protected void Throw(FighterCombat fighter, Vector3 step, float seconds)
    {
        if (fighter.Space.FighterInWay(fighter.Seat, attacker, step) is { } other)
            fighter.RunInto(other, step);
        else
            fighter.MoveBy(step, seconds);
    }
}

/// <summary>The fighter is thrown up or away, in a straight line.</summary>
internal sealed class ThrownState(int attacker, FighterReaction reaction, Vector3 direction, float length) : LaunchedState(attacker)
{
    private float _time;

    public override FighterReaction Reaction => reaction;

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        float left = length - _time;
        if (left <= Rounding)
        {
            fighter.EndReaction(canBeDizzy: true);
            return;
        }

        _time += seconds;
        Throw(fighter, direction * fighter.Settings.Reactions.LaunchSpeed * Math.Min(left, seconds), seconds);
    }
}

/// <summary>The fighter falls to the ground, faster and faster, then bounces and stays down for a while.</summary>
internal sealed class FallingState(int attacker) : LaunchedState(attacker)
{
    private float _time;
    private bool _hasLanded;

    public override FighterReaction Reaction => FighterReaction.LaunchedDown;

    public override void Update(FighterCombat fighter, float seconds)
    {
        MeleeReactions reactions = fighter.Settings.Reactions;
        fighter.Motion = FlightMotion.Stop;
        if (!_hasLanded && fighter.Body.IsOnGround)
        {
            _hasLanded = true;
            _time = 0;
        }

        float before = _time;
        _time += seconds;
        if (!_hasLanded)
        {
            Throw(fighter, Fall(reactions, before, _time), seconds);
            return;
        }

        if (before >= reactions.Bounces.Sum(bounce => bounce.Seconds) + reactions.LieSeconds - Rounding)
            fighter.EndReaction(canBeDizzy: true);
        else
            fighter.MoveBy(Vector3.Up * (Height(reactions, _time) - Height(reactions, before)), seconds);
    }

    /// <summary>The way a fighter falls between two times of its fall.</summary>
    public static Vector3 Fall(MeleeReactions reactions, float from, float to)
        => -Vector3.Up * (reactions.FallSpeed * (to - from) + reactions.FallGravity * (to * to - from * from) / 2);

    private static float Height(MeleeReactions reactions, float time)
    {
        foreach (MeleeBounce bounce in reactions.Bounces)
        {
            if (time < bounce.Seconds)
                return bounce.Speed * time - bounce.Gravity * time * time / 2;
            time -= bounce.Seconds;
        }

        return 0;
    }
}

/// <summary>The fighter gets up, or stays dizzy.</summary>
internal sealed class RecoveringState(FighterReaction reaction, float length) : ReactionState
{
    private float _time;

    public override FighterCondition Condition => reaction == FighterReaction.Dizzy ? FighterCondition.Dizzy : FighterCondition.GettingUp;
    public override FighterReaction Reaction => reaction;
    public override bool IsProtected => reaction == FighterReaction.GettingUp;

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        if (_time < length - Rounding)
        {
            _time += seconds;
            return;
        }

        // Nobody comes back exhausted from its dizziness.
        if (reaction == FighterReaction.Dizzy)
            fighter.Flight.Energy.SetKi(Math.Max(fighter.Ki, fighter.FlightSettings.RecoveredKi));
        fighter.BecomeFree();
    }
}

/// <summary>The fighter falls and stays on the ground until the end of the battle.</summary>
internal sealed class KnockedOutState : ReactionState
{
    private float _time;

    public override FighterCondition Condition => FighterCondition.Defeated;
    public override FighterReaction Reaction => FighterReaction.KnockedOut;

    public override FighterActionSet Allowed(FighterCombat fighter) => default;

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        if (!fighter.Body.IsOnGround)
            fighter.MoveBy(FallingState.Fall(fighter.Settings.Reactions, _time, _time + seconds), seconds);
        _time += seconds;
    }
}
