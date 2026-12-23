using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The rules of the blows, the same for every attack.</summary>
internal sealed class HitResolver(BattleFighters battle) : IHitResolver
{
    public KiBlastResponse RespondToKiBlast(int shooter, int target)
    {
        FighterCombat fighter = battle.Fighter(target);
        CombatState state = StateOf(fighter);
        if (shooter == target || BattleSeats.TeamOf(shooter) == BattleSeats.TeamOf(target) || IsOut(fighter, state) || state is ReactionState { IsProtected: true })
            return KiBlastResponse.PassThrough;
        return fighter.Flight.Energy.HasAura || state.Action == FighterAction.Strike ? KiBlastResponse.Deflect : KiBlastResponse.Hit;
    }

    public HitResult Resolve(in HitRequest hit)
    {
        FighterCombat attacker = battle.Fighter(hit.Attacker), target = battle.Fighter(hit.Target);
        CombatState state = StateOf(target);
        bool isBlast = hit.Attack == FighterAction.Shoot;
        if (attacker == target || IsOut(target, state)
            || (isBlast && RespondToKiBlast(hit.Attacker, hit.Target) != KiBlastResponse.Hit)
            || (state is ReactionState { IsProtected: true } reaction && !Reaches(hit, reaction)))
        {
            return new HitResult(HitOutcome.Ignored);
        }

        if (FighterCombat.CanCounter(target, state, attacker, hit.Attack) && target.AskedToCounter(hit.Attack))
        {
            battle.Publish(new HitCountered(hit.Time, hit.Attacker, hit.Target, hit.Attack, hit.Position));
            attacker.BecomeFree();
            attacker.Motion = FlightMotion.Stop;
            target.StartAttack(Answer(target, hit.Attack), BlowState.Start.Counter);
            target.Motion = FlightMotion.Stop;
            return new HitResult(HitOutcome.Countered);
        }

        // Any blast can be guarded, but only the blows of the opponent the fighter faces, and never those of a rush.
        if (state is GuardState guard && (isBlast || (target.Target == hit.Attacker && !IsRush(hit.Attack))))
        {
            guard.Push(Away(attacker, target), battle.Settings.Reactions.GuardPushSeconds);
            battle.Publish(new HitGuarded(hit.Time, hit.Attacker, hit.Target, hit.Attack, hit.Position));
            return new HitResult(HitOutcome.Guarded);
        }

        float contribution = Contribution(attacker, hit);
        Count(attacker, target, hit);
        if (hit.Attack is not (FighterAction.Strike or FighterAction.Shoot))
            target.Flight.Energy.SetAura(false);
        FighterReaction effect = ReactionTo(hit.Attack);
        battle.Publish(new HitLanded(hit.Time, hit.Attacker, hit.Target, hit.Attack, effect, hit.Position, attacker.Combo));
        battle.Publish(new GaugeContributed(hit.Time, hit.Attacker, contribution));
        target.LockTarget();
        React(attacker, target, hit.Attack, effect);
        return new HitResult(HitOutcome.Landed, effect, contribution, attacker.Combo);
    }

    // Several blows of the same moment all see the fighters as they were before the first one.
    private static CombatState StateOf(FighterCombat fighter) => fighter.StateBeforeBlows ?? fighter.State;

    private static bool IsRush(FighterAction attack)
        => attack is FighterAction.RushForward or FighterAction.RushClockwise or FighterAction.RushCounterclockwise;

    /// <summary>No blow reaches the fighter at all.</summary>
    private static bool IsOut(FighterCombat fighter, CombatState state)
        => state is KnockedOutState or EscapeState
           || fighter.State is KnockedOutState
           || fighter.IsSuspended;

    private static bool Reaches(in HitRequest hit, ReactionState reaction)
        => (reaction.Condition == FighterCondition.HitByRush && IsRush(hit.Attack))
           || hit.IsChained;

    private static FighterAction Answer(FighterCombat fighter, FighterAction attack)
    {
        if (attack != FighterAction.LaunchForward)
            return FighterAction.LaunchForward;
        return fighter.Body.IsOnGround ? FighterAction.LaunchUp : FighterAction.LaunchDown;
    }

    private float Contribution(FighterCombat attacker, in HitRequest hit)
    {
        if (hit.Attack == FighterAction.Shoot)
            return hit.Power * battle.Settings.ShotGauge;
        bool hasAura = attacker.Flight.Energy.HasAura;
        if (StateOf(attacker) is BlowState { IsCounter: true })
            return hasAura ? attacker.Stats.AuraCounterGauge : attacker.Stats.CounterGauge;
        float gauge = (hasAura ? attacker.Stats.AuraGauge : attacker.Stats.Gauge).Of(hit.Attack);
        return IsRush(hit.Attack) ? gauge / battle.Settings.Rush.Blows : gauge;
    }

    /// <summary>Counts the attacks given in a chain, a whole rush as one.</summary>
    private void Count(FighterCombat attacker, FighterCombat target, in HitRequest hit)
    {
        if (hit.Attack is FighterAction.Strike or FighterAction.Shoot || (IsRush(hit.Attack) && StateOf(attacker) is RushState { HasLanded: true }))
            return;
        if (!hit.IsChained)
        {
            attacker.SetCombo(0);
            target.ClearDizziness();
            return;
        }

        MeleeCombo combo = battle.Settings.Combo;
        attacker.SetCombo(attacker.Combo == 0 ? combo.First : Math.Min(attacker.Combo + 1, combo.Maximum));
        target.AddDizziness(combo.DizzySeconds);
    }

    private static FighterReaction ReactionTo(FighterAction attack) => attack switch
    {
        FighterAction.LaunchUp => FighterReaction.LaunchedUp,
        FighterAction.LaunchDown => FighterReaction.LaunchedDown,
        FighterAction.LaunchForward => FighterReaction.LaunchedAway,
        _ => FighterReaction.Stagger,
    };

    private void React(FighterCombat attacker, FighterCombat target, FighterAction attack, FighterReaction effect)
    {
        MeleeReactions data = battle.Settings.Reactions;
        switch (effect)
        {
            case FighterReaction.LaunchedUp:
                target.React(new ThrownState(attacker.Seat, effect, Vector3.Up, data.LaunchUpSeconds));
                break;
            case FighterReaction.LaunchedAway:
                target.React(new ThrownState(attacker.Seat, effect, Away(attacker, target), data.LaunchForwardSeconds));
                break;
            case FighterReaction.LaunchedDown:
                target.React(new FallingState(attacker.Seat));
                break;
            case FighterReaction.Stagger when StateOf(attacker) is RushState rush && IsRush(attack):
                Vector3 push = rush.Push(attacker.Settings.Rush);
                if (target.State is StaggerState { Condition: FighterCondition.HitByRush } stagger)
                    stagger.Continue(push, battle.Settings.Rush.BlowSeconds);
                else
                    target.Stagger(FighterCondition.HitByRush, push, battle.Settings.Rush.BlowSeconds);
                break;
            default:
                target.Stagger(attack == FighterAction.Shoot ? FighterCondition.HitByShot : FighterCondition.HitByStrike,
                    Away(attacker, target) * data.StaggerPushSpeed, data.StaggerPushSeconds);
                break;
        }
    }

    /// <summary>The horizontal direction from a fighter to another one.</summary>
    private static Vector3 Away(FighterCombat attacker, FighterCombat target)
    {
        Vector3 way = target.Body.Position - attacker.Body.Position;
        way.Y = 0;
        return way.Length() > 0.01f ? Vector3.Normalize(way) : attacker.Facing;
    }
}
