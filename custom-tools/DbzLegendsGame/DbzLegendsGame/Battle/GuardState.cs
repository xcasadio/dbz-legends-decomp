using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>The fighter guards as long as the order is held. A guarded blow pushes it a little.</summary>
internal sealed class GuardState : CombatState
{
    private Vector3 _push;
    private float _pushLeft;
    private bool _isHeld = true;

    public override FighterAction Action => FighterAction.Guard;

    public override FighterActionSet Allowed(FighterCombat fighter) => FreeState.Actions(fighter);

    public override void Order(FighterCombat fighter, in FighterOrders orders)
    {
        if (!fighter.TryStart(orders))
            _isHeld = orders.Guard;
    }

    public void Push(Vector3 direction, float seconds)
    {
        _push = direction;
        _pushLeft = seconds;
    }

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.FaceOpponent();
        fighter.Motion = FlightMotion.Stop;
        if (_pushLeft > Rounding)
        {
            fighter.MoveBy(_push * fighter.Settings.Reactions.GuardPushSpeed * Math.Min(_pushLeft, seconds), seconds);
            _pushLeft -= seconds;
        }
        else if (!_isHeld || fighter.Flight.Energy.IsExhausted)
        {
            fighter.BecomeFree();
        }
    }
}
