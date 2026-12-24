using DbzLegendsGame.Battle;

namespace DbzLegendsGame.Tests;

/// <summary>
/// The melee values of the game per step (docs/FIGHTER_MELEE_COMBAT.md and docs/FIGHTER_MELEE_TABLES.md), given here per second.
/// The converter tests check that the disc gives the same.
/// </summary>
internal static class MeleeValues
{
    private const double Step = FlightValues.Step;

    public static readonly BattleMeleeSettings Settings = new()
    {
        ActionKi = 400,
        BlowBackLength = 25,
        BlowFrontLength = 45,
        BlowHeight = 30,
        DownBlowLength = 7,
        CatchDistance = 200,
        HomingSpeed = (float)(200 / Step),
        Strike = new MeleeAttack
        {
            WindupSeconds = 0, ApproachSeconds = 0, ApproachSpeed = 0, ApproachRiseSpeed = 0, StrikeDistance = 0, StrikeHeight = 0,
            HitStartSeconds = 0, HitEndSeconds = Steps(9), AfterHitSeconds = null, MissSeconds = Steps(15),
        },
        LaunchUp = new MeleeAttack
        {
            WindupSeconds = 0, ApproachSeconds = Steps(3), ApproachSpeed = Speed(32), ApproachRiseSpeed = 0, StrikeDistance = 36, StrikeHeight = 0,
            HitStartSeconds = Steps(6), HitEndSeconds = Steps(10), AfterHitSeconds = Steps(8), MissSeconds = Steps(22),
        },
        LaunchDown = new MeleeAttack
        {
            WindupSeconds = 0, ApproachSeconds = Steps(2), ApproachSpeed = Speed(16), ApproachRiseSpeed = Speed(28), StrikeDistance = 0, StrikeHeight = 50,
            HitStartSeconds = Steps(8), HitEndSeconds = Steps(10), AfterHitSeconds = Steps(13), MissSeconds = Steps(22),
        },
        LaunchForward = new MeleeAttack
        {
            WindupSeconds = Steps(3), ApproachSeconds = Steps(6), ApproachSpeed = Speed(32), ApproachRiseSpeed = 0, StrikeDistance = 60, StrikeHeight = 0,
            HitStartSeconds = Steps(11), HitEndSeconds = Steps(12), AfterHitSeconds = Steps(11), MissSeconds = Steps(31),
        },
        Rush = new MeleeRush
        {
            Blows = 50, BlowSeconds = Steps(2), Seconds = Steps(112), Distance = 60, TurnSeconds = Steps(16), SwayDistance = 60, SwaySeconds = Steps(8),
            RiseSpeed = Speed(2), SinkSpeed = Speed(2), PushSpeed = Speed(4),
        },
        Chase = new MeleeChase { Speed = Speed(100), Distance = 100, MinimumSeconds = Steps(1) },
        Dust = new MeleeDust { SpacingSeconds = Steps(1), ChaseSeconds = Steps(2), ChaseCycleSeconds = Steps(4) },
        Reactions = new MeleeReactions
        {
            StaggerSeconds = Steps(15), StaggerPushSpeed = Speed(2), StaggerPushSeconds = Steps(8),
            GuardPushSpeed = Speed(10), GuardPushSeconds = Steps(2),
            LaunchSpeed = Speed(80), LaunchUpSeconds = Steps(8), LaunchForwardSeconds = Steps(10),
            FallSpeed = Speed(14), FallGravity = Gravity(28),
            Bounces =
            [
                new MeleeBounce { Speed = Speed(30), Gravity = Gravity(12) },
                new MeleeBounce { Speed = Speed(14), Gravity = Gravity(4) },
            ],
            LieSeconds = Steps(41), GetUpSeconds = Steps(10),
        },
        Combo = new MeleeCombo { First = 2, Maximum = 99, Seconds = Steps(21), DizzySeconds = Steps(12) },
        CounterSeconds = Steps(5),
        CounterApproachSeconds = Steps(4),
        EscapeSeconds = Steps(6),
        EscapeSpeed = Speed(50),
        TargetLockSeconds = Steps(60),
        ShotGauge = 133.2f,
    };

    public static readonly FighterMeleeStats First = new()
    {
        Number = 1,
        Ki = Values(1200, 1400, 1400, 1400, 1400, 1400, 1400),
        CounterKi = 2400, EscapeKi = 4000, AssistKi = 4000,
        Gauge = Values(666, 2664, 2664, 3330, 3996, 3996, 3996),
        AuraGauge = Values(666, 4662, 4662, 3996, 5328, 6660, 6660),
        CounterGauge = 2664, AuraCounterGauge = 3996,
        VoiceBank = 1,
    };

    public static float Steps(int count) => (float)(count * Step);

    public static float Speed(double perStep) => (float)(perStep / Step);

    private static float Gravity(double perStep) => (float)(perStep / (Step * Step));

    private static MeleeAttackValues Values(float strike, float up, float down, float away, float forward, float clockwise, float counterclockwise) => new()
    {
        Strike = strike, LaunchUp = up, LaunchDown = down, LaunchForward = away,
        RushForward = forward, RushClockwise = clockwise, RushCounterclockwise = counterclockwise,
    };
}
