using DbzLegendsGame.Battle;

namespace DbzLegendsGame.Tests;

/// <summary>
/// The values of the game per step, as measured in the emulator on 2026-12-23 (openspec/changes/add-battle-flight,
/// design.md), given here per second. Three values are not measured: the angle of
/// the side dash is ours, the acceleration lasts the 4 steps of the ramp of the game, and the exhaustion has the 60 steps written in the game, not the 61 its counter takes. The converter
/// tests check that VS.EXE gives the same.
/// </summary>
internal static class FlightValues
{
    public const double Step = 1 / 19.942;

    /// <summary>The rates the results are checked at.</summary>
    public static readonly int[] Rates = [30, 60, 144];

    public static readonly BattleFlightSettings Settings = new()
    {
        AccelerationSeconds = (float)(4 * Step),
        AuraSpeedFactor = 1.5f,
        ApproachDistance = 25,
        DashSpeed = (float)(50 / Step),
        DashSeconds = (float)(15 * Step),
        SideDashDegrees = 20,
        BackDashDegrees = 45,
        StartKi = 16000,
        MaximumKi = 16000,
        ChargeKiPerSecond = (float)(300 / Step),
        ExhaustionKi = 400,
        ExhaustionSeconds = (float)(60 * Step),
        RecoveredKi = 400,
    };

    public static readonly FighterFlightStats First = Fighter(1, 37, 35, 42), Slowest = Fighter(25, 31, 30, 64);

    private static FighterFlightStats Fighter(int number, int forward, int back, int aura) => new()
    {
        Number = number,
        ForwardSpeed = (float)(forward / Step),
        BackSpeed = (float)(back / Step),
        AuraKiPerSecond = (float)(aura / Step),
    };
}
