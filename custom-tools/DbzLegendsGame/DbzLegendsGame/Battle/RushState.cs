using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>Many blows, all landing, around an opponent that can only escape.</summary>
internal sealed class RushState(FighterAction rush, bool isChained) : CombatState
{
    public static readonly FighterActionSet Rushes = FighterActionSet.Of(FighterAction.RushForward, FighterAction.RushClockwise, FighterAction.RushCounterclockwise);

    private static readonly FighterActionSet Launches = FighterActionSet.Of(FighterAction.LaunchUp, FighterAction.LaunchDown, FighterAction.LaunchForward);

    private Vector3 _firstSide;
    private float _time;
    private int _blows;

    public override FighterAction Action => rush;
    public override bool IsChained => isChained;
    public override AttackProgress Progress => new(AttackPhase.Strike);

    /// <summary>The rush has already hit: its next blows belong to the same attack.</summary>
    public bool HasLanded { get; private set; }

    public override void Touch(bool hasLanded) => HasLanded |= hasLanded;

    /// <summary>The way the opponent goes under the blows.</summary>
    public Vector3 Push(MeleeRush data) => rush switch
    {
        FighterAction.RushClockwise => Vector3.Up * data.RiseSpeed,
        FighterAction.RushCounterclockwise => -Vector3.Up * data.SinkSpeed,
        _ => -_firstSide * data.PushSpeed,
    };

    public override void Enter(FighterCombat fighter)
    {
        fighter.FaceOpponent();
        _firstSide = -fighter.Facing;
        fighter.Publish(new AttackStarted(fighter.Time, fighter.Seat, rush, IsChained));
    }

    public override void Exit(FighterCombat fighter) => fighter.Publish(new AttackEnded(fighter.Time, fighter.Seat, rush, IsChained));

    public override FighterActionSet Allowed(FighterCombat fighter) => fighter.Ki >= fighter.Settings.ActionKi ? Launches : default;

    public override void Order(FighterCombat fighter, in FighterOrders orders) => fighter.TryStart(orders);

    public override void Update(FighterCombat fighter, float seconds)
    {
        MeleeRush data = fighter.Settings.Rush;
        fighter.Motion = FlightMotion.Stop;
        bool isOpponentLost = HasLanded && fighter.Opponent.Seen.Status.Condition != FighterCondition.HitByRush;
        if (_time >= data.Seconds - Rounding || (_blows < data.Blows && (isOpponentLost || (_blows > 0 && !HasLanded))))
        {
            fighter.BecomeFree();
            return;
        }

        for (; _blows < data.Blows && _time + seconds > _blows * data.BlowSeconds; _blows++)
        {
            // The rush ends with the ki.
            if (fighter.Ki < fighter.FlightSettings.ExhaustionKi)
            {
                fighter.BecomeFree();
                return;
            }

            fighter.Spend(fighter.Stats.Ki.Of(rush) / data.Blows);
            fighter.Hit(rush, fighter.Opponent.Body.Position + Vector3.Up * fighter.Settings.BlowHeight);
        }

        _time += seconds;
        if (isOpponentLost)
            return;
        fighter.FaceOpponent();
        fighter.MoveTo(fighter.Opponent.Body.Position + Side(data) * data.Distance, seconds);
    }

    /// <summary>Where the fighter is around its opponent, for a distance of 1. It stops there after the last blow.</summary>
    private Vector3 Side(MeleeRush data)
    {
        float time = Math.Min(_time, data.Blows * data.BlowSeconds);
        if (rush == FighterAction.RushForward)
        {
            Vector3 right = Vector3.Cross(Vector3.Up, _firstSide);
            return _firstSide + right * (data.SwayDistance / data.Distance * MathF.Sin(MathHelper.TwoPi * time / data.SwaySeconds));
        }

        float turn = MathHelper.TwoPi * time / data.TurnSeconds;
        // Seen from above, clockwise is a negative angle around "up".
        return Vector3.Transform(_firstSide, Quaternion.CreateFromAxisAngle(Vector3.Up, rush == FighterAction.RushClockwise ? -turn : turn));
    }
}
