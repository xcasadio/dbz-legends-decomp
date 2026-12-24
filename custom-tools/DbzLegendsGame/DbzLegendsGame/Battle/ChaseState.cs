using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The fighter flies after the opponent it launched, and can attack it again when it arrives.</summary>
internal sealed class ChaseState : CombatState
{
    private static readonly FighterActionSet FollowUps = FighterActionSet.Of(
        FighterAction.LaunchUp, FighterAction.LaunchDown, FighterAction.LaunchForward,
        FighterAction.RushForward, FighterAction.RushClockwise, FighterAction.RushCounterclockwise);

    private float _time;
    private bool _isOver;
    private FighterAction? _followUp;

    public override FighterAction Action => FighterAction.Chase;
    public override bool IsChained => true;

    public override FighterActionSet Allowed(FighterCombat fighter) => FollowUps;

    /// <summary>The attack asked for on the way starts at the end: this order is kept.</summary>
    public override void Order(FighterCombat fighter, in FighterOrders orders)
    {
        if (orders.Attack is not { } attack)
            return;
        bool isAccepted = FollowUps.Contains(attack);
        if (isAccepted)
            _followUp = attack;
        fighter.Publish(new OrderRequested(fighter.Time, fighter.Seat, attack, isAccepted));
    }

    public override void Enter(FighterCombat fighter)
        => fighter.Publish(new AttackStarted(fighter.Time, fighter.Seat, FighterAction.Chase, IsChained: true));

    public override void Exit(FighterCombat fighter)
        => fighter.Publish(new AttackEnded(fighter.Time, fighter.Seat, FighterAction.Chase, IsChained: true));

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        Vector3 way = fighter.Opponent.Body.Position - fighter.Body.Position;
        float distance = way.Length();
        MeleeChase chase = fighter.Settings.Chase;
        _isOver |= fighter.IsBlocked;
        bool isNear = distance <= chase.Distance + 1;
        if (_isOver || (isNear && _time >= chase.MinimumSeconds - Rounding))
        {
            Arrive(fighter);
            return;
        }

        _time += seconds;
        fighter.FaceOpponent();
        if (isNear)
            return;
        Vector3 step = way / distance * Math.Min(chase.Speed * seconds, distance - chase.Distance);
        _isOver = fighter.Space.FighterInWay(fighter.Seat, fighter.Target, step) is not null;
        if (!_isOver)
            fighter.MoveBy(step, seconds);
    }

    private void Arrive(FighterCombat fighter)
    {
        FighterStatus opponent = fighter.Opponent.Seen.Status;
        bool canFollow = fighter.Opponent.Seen.Reaction != FighterReaction.Stagger && opponent.Condition != FighterCondition.Defeated && !_isOver;
        if (_followUp is not { } attack || !canFollow)
            fighter.BecomeFree();
        else
            fighter.StartAttack(attack, BlowState.Start.Chained);
    }
}
