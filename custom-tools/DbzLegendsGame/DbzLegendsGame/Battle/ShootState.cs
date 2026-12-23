using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The fighter loads its ki blasts, then sends them when the order is released. The volley does the work.</summary>
internal sealed class ShootState(IKiBlastVolley volley) : CombatState
{
    private bool _isHeld = true;
    private bool _isReleased;

    public override FighterAction Action => FighterAction.Shoot;

    public override void Enter(FighterCombat fighter)
    {
        volley.Start();
        fighter.Publish(new AttackStarted(fighter.Time, fighter.Seat, FighterAction.Shoot, IsChained: false));
    }

    public override void Exit(FighterCombat fighter)
    {
        if (!volley.IsFinished)
            volley.Cancel();
        fighter.Publish(new AttackEnded(fighter.Time, fighter.Seat, FighterAction.Shoot, IsChained: false));
    }

    public override void Order(FighterCombat fighter, in FighterOrders orders) => _isHeld &= orders.Shoot;

    public override void Update(FighterCombat fighter, float seconds)
    {
        fighter.Motion = FlightMotion.Stop;
        if (_isReleased && volley.IsFinished)
        {
            fighter.BecomeFree();
            return;
        }

        fighter.FaceOpponent();
        volley.Update(_isHeld, seconds);
        if (!_isHeld && !_isReleased)
        {
            _isReleased = true;
            fighter.Publish(new ShotsRequested(fighter.Time, fighter.Seat, volley.Charge, volley.Shots));
        }
    }
}
