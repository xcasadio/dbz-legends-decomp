using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The fighter leaves a launch or a rush with a short dash. Nothing can hit it.</summary>
internal sealed class EscapeState(DashSide side) : CombatState
{
    private Vector3 _direction;
    private float _time;

    public override FighterAction Action => FighterAction.Escape;

    public override void Enter(FighterCombat fighter)
    {
        fighter.FaceOpponent();
        Vector3 right = Vector3.Cross(fighter.Facing, Vector3.Up);
        _direction = side switch
        {
            DashSide.Left => -right,
            DashSide.Right => right,
            // Unlike a dash, this one goes straight down.
            DashSide.Back => -Vector3.Up,
            _ => Vector3.Up,
        };
    }

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        float left = fighter.Settings.EscapeSeconds - _time;
        if (left <= Rounding)
        {
            fighter.BecomeFree();
            return;
        }

        fighter.MoveBy(_direction * fighter.Settings.EscapeSpeed * Math.Min(left, seconds), seconds);
        _time += seconds;
    }
}
