using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>A strike or a launch: the fighter comes to its opponent, strikes once and finishes its movement.</summary>
internal sealed class BlowState : CombatState
{
    /// <summary>Why the fighter attacks: it changes the way it comes, and who it can reach.</summary>
    public enum Start
    {
        Free,
        Chained,
        Counter,
        Assist,
    }

    // The fighter is at its place when it is this near.
    private const float JoinTolerance = 1;

    private readonly FighterAction _attack;
    private readonly Start _start;

    private MeleeAttack _data = null!;

    // From the start of the strike: negative during the approach.
    private float _time;
    private float _end;
    private bool _isJoining;
    private bool _hasJoined;
    private bool _hasTouched;
    private bool _hasLanded;
    private bool _gaveChaseUp;
    private bool _isSecondStrike;

    public BlowState(FighterAction attack, Start start = Start.Free)
    {
        _attack = attack;
        _start = start;
    }

    public override FighterAction Action => _attack;
    public override bool IsChained => _start == Start.Chained;

    public bool IsCounter => _start == Start.Counter;

    public override AttackProgress Progress => new(
        _time >= -Rounding ? AttackPhase.Strike
        : _start == Start.Free && _time < -_data.ApproachSeconds - Rounding ? AttackPhase.Windup
        : AttackPhase.Approach, _isSecondStrike, IsCounter, _start == Start.Assist, _hasJoined);

    /// <summary>The time before the blow can land, or null when it cannot any more.</summary>
    public float? SecondsBeforeHit => _hasTouched || _time >= _data.HitEndSeconds ? null : Math.Max(_data.HitStartSeconds - _time, 0);

    public override void Enter(FighterCombat fighter)
    {
        _data = fighter.Settings.Of(_attack);
        _end = _data.MissSeconds;
        _time = _start switch
        {
            Start.Free => -_data.WindupSeconds - _data.ApproachSeconds,
            Start.Counter => -fighter.Settings.CounterApproachSeconds,
            _ => 0,
        };
        _isJoining = _start is not Start.Free;
        // The game has two strikes and takes one of them at random.
        _isSecondStrike = _attack == FighterAction.Strike && fighter.Random.Next(2) == 1;
        fighter.FaceOpponent();
        fighter.Publish(new AttackStarted(fighter.Time, fighter.Seat, _attack, IsChained));
    }

    public override void Exit(FighterCombat fighter)
        => fighter.Publish(new AttackEnded(fighter.Time, fighter.Seat, _attack, IsChained));

    public override FighterActionSet Allowed(FighterCombat fighter)
    {
        // Only a strike that staggers the opponent opens a rush.
        if (_attack == FighterAction.Strike)
            return fighter.Opponent.Seen.Status.Condition == FighterCondition.HitByStrike ? RushState.Rushes : default;
        return CanChase(fighter) ? FighterActionSet.Of(FighterAction.Chase) : default;
    }

    private bool CanChase(FighterCombat fighter) => _hasLanded && !_gaveChaseUp && fighter.Ki >= fighter.Settings.ActionKi;

    public override void Order(FighterCombat fighter, in FighterOrders orders)
    {
        bool isStarted = fighter.TryStart(orders);
        // Another direction gives the chase up.
        if (!isStarted && _hasLanded && (orders.Attack is not null || orders.Flight.ForwardPressed || orders.Flight.BackPressed || orders.Flight.Dash is not null))
            _gaveChaseUp = true;
    }

    public override void Touch(bool hasLanded)
    {
        _hasTouched = true;
        _hasLanded = hasLanded;
        if (_data.AfterHitSeconds is { } after)
            _end = Math.Max(_time, _data.HitStartSeconds) + after;
    }

    public override void Update(FighterCombat fighter, float seconds)
    {
        float before = _time;
        _time += seconds;
        fighter.Motion = FlightMotion.Stop;
        if (before < -Rounding)
        {
            Approach(fighter, before, seconds);
            return;
        }

        if (before >= _end - Rounding)
        {
            fighter.BecomeFree();
            return;
        }

        if (_isJoining && !_hasTouched)
            Join(fighter, before, seconds);
        if (!_hasTouched && _time > _data.HitStartSeconds && before < _data.HitEndSeconds)
            Strike(fighter);
    }

    private void Approach(FighterCombat fighter, float before, float seconds)
    {
        // The approach can start and end inside this update.
        float start = _start == Start.Free ? Math.Max(before, -_data.ApproachSeconds) : before;
        bool isLast = _time >= -Rounding;
        float left = (isLast ? 0 : _time) - start;
        if (left <= Rounding)
            return;

        fighter.FaceOpponent();
        Vector3 way = fighter.Opponent.Body.Position - fighter.Body.Position;
        float distance = way.Length();
        Vector3 toward = distance > 0 ? way / distance : fighter.Facing;
        Vector3 step = (toward * _data.ApproachSpeed + Vector3.Up * _data.ApproachRiseSpeed) * left;

        // Too close for the whole approach: the fighter strikes at once. An answer keeps its time.
        if (distance - _data.ApproachSpeed * left <= _data.StrikeDistance)
        {
            if (_start == Start.Free)
                _time = 0;
            _isJoining = true;
            Join(fighter, 0, seconds);
            return;
        }

        if (fighter.IsStoppedBySomething(step))
            return;
        fighter.MoveBy(step, seconds);
        if (isLast && (distance <= fighter.Settings.CatchDistance || _start != Start.Free))
            _isJoining = true;
    }

    /// <summary>Goes to the place of the strike. In a chain the fighter stays there until its blow.</summary>
    private void Join(FighterCombat fighter, float before, float seconds)
    {
        Vector3 place = fighter.Opponent.Body.Position - fighter.Facing * _data.StrikeDistance + Vector3.Up * _data.StrikeHeight;
        _hasJoined |= (place - fighter.Body.Position).Length() <= JoinTolerance;
        fighter.MoveTo(place, seconds);
        if (_start == Start.Free && before + seconds >= fighter.Settings.CatchDistance / fighter.Settings.HomingSpeed)
            _isJoining = false;
    }

    private void Strike(FighterCombat fighter)
    {
        BattleMeleeSettings settings = fighter.Settings;
        Vector3 feet = fighter.Body.Position;
        Vector3 from = feet, to = feet - Vector3.Up * settings.DownBlowLength;
        if (_attack != FighterAction.LaunchDown)
        {
            fighter.FaceOpponent();
            Vector3 height = feet + Vector3.Up * settings.BlowHeight;
            from = height - fighter.Facing * settings.BlowBackLength;
            to = height + fighter.Facing * settings.BlowFrontLength;
        }

        if (fighter.Space.Touches(fighter.Target, from, to))
            fighter.Hit(_attack, to);
    }
}
