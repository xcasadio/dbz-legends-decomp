using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The result of one draw.</summary>
/// <param name="Action">What to do, or null to do nothing.</param>
/// <param name="IsRetreat">Goes back to charge the ki afterwards.</param>
/// <param name="IsHesitation">Nothing to do, and no other try before a while.</param>
public readonly record struct FighterAiChoice(FighterAction? Action, bool LightsAura = false, bool IsRetreat = false, bool IsHesitation = false)
{
    public static readonly FighterAiChoice Nothing = default;
    public static readonly FighterAiChoice Hesitation = new(null, IsHesitation: true);
}

/// <summary>The draws of the fighters driven by the game. They remember nothing: the same random numbers give the same choices.</summary>
public sealed class FighterAiRules(FighterAiSettings settings, Random random)
{
    private static readonly DashSide[] EvasionSides = [DashSide.Up, DashSide.Left, DashSide.Right];

    public bool Roll(int percent) => random.NextDouble() * 100 < percent;

    /// <summary>What a fighter that is free does.</summary>
    public FighterAiChoice Act(FighterAiHabits habits, in FighterAiSituation situation)
    {
        if (CloseRange(habits, situation.Distance) is { } close)
        {
            if (situation.Ki < close.LowKi)
                return FindKi(habits, situation) ?? FighterAiChoice.Hesitation;
            if (situation.HeightGap < settings.HeightGap)
                return ActClose(close, situation);
        }

        FighterAiFarRange far = FarRange(habits, situation.Distance);
        if (situation.Ki < far.LowKi && Roll(far.ChargePercent))
            return new FighterAiChoice(FighterAction.Charge);
        return ActFar(far, situation);
    }

    /// <summary>How to get ki back, or null if there is enough or if the fighter takes the risk.</summary>
    public FighterAiChoice? FindKi(FighterAiHabits habits, in FighterAiSituation situation)
    {
        if (CloseRange(habits, situation.Distance) is not { } close)
        {
            FighterAiFarRange far = FarRange(habits, situation.Distance);
            return situation.Ki < far.LowKi && Roll(far.ChargePercent) ? new FighterAiChoice(FighterAction.Charge) : null;
        }

        if (situation.Ki >= close.LowKi)
            return null;
        if (situation.Target.Condition == FighterCondition.Exhausted)
            return new FighterAiChoice(FighterAction.Charge);
        if (!Roll(close.RetreatPercent))
            return null;
        bool lightsAura = situation.Ki >= settings.EvadeKi && Roll(close.RetreatAuraPercent);
        return new FighterAiChoice(FighterAction.Back, lightsAura, IsRetreat: true);
    }

    /// <summary>The rush after a strike that hit, or null.</summary>
    public FighterAction? RushAfterStrike(FighterAiNearRange near) => Pick(
        (near.RushForwardPercent, FighterAction.RushForward),
        (near.RushClockwisePercent, FighterAction.RushClockwise),
        (near.RushCounterclockwisePercent, FighterAction.RushCounterclockwise));

    public bool GoesOn(FighterAiHabits habits, int comboLength)
        => Roll(habits.ComboPercents[Math.Clamp(comboLength, 1, habits.ComboPercents.Count) - 1]);

    /// <summary>The attack that follows another one in a combo.</summary>
    public FighterAction FollowUp(FighterAiFollowUps followUps, FighterAction previous)
    {
        FighterAiFollowUp next = previous switch
        {
            FighterAction.LaunchForward => followUps.LaunchForward,
            FighterAction.LaunchUp => followUps.LaunchUp,
            FighterAction.LaunchDown => followUps.LaunchDown,
            FighterAction.RushForward => followUps.RushForward,
            FighterAction.RushClockwise => followUps.RushClockwise,
            _ => followUps.RushCounterclockwise,
        };
        return Pick(
            (next.LaunchForwardPercent, FighterAction.LaunchForward),
            (next.LaunchUpPercent, FighterAction.LaunchUp),
            (next.LaunchDownPercent, FighterAction.LaunchDown),
            (next.RushForwardPercent, FighterAction.RushForward),
            (next.RushClockwisePercent, FighterAction.RushClockwise)) ?? FighterAction.RushCounterclockwise;
    }

    public DashSide EvasionSide() => EvasionSides[random.Next(EvasionSides.Length)];

    /// <summary>
    /// The time to go on after an attack that hit, more and more likely as the time passes.
    /// </summary>
    /// <param name="elapsed">The time already passed: the result is not before.</param>
    public float FollowUpTime(float elapsed)
    {
        double spread = settings.FollowUpSpreadSeconds;
        // 1 - NextDouble is never zero.
        return (float)Math.Sqrt(elapsed * (double)elapsed - 2 * spread * spread * Math.Log(1 - random.NextDouble()));
    }

    /// <summary>How long a move started at this distance lasts at least.</summary>
    public float MoveSeconds(FighterAiHabits habits, float distance)
        => CloseRange(habits, distance)?.MoveSeconds ?? FarRange(habits, distance).MoveSeconds;

    public float ShotSeconds(FighterAiHabits habits, float distance)
        => CloseRange(habits, distance)?.ShotSeconds ?? FarRange(habits, distance).ShotSeconds;

    private FighterAiChoice ActClose(FighterAiCloseRange range, in FighterAiSituation situation)
    {
        if (situation.Target.IsAttacking && Roll(range.GuardPercent))
            return new FighterAiChoice(FighterAction.Guard);
        return new FighterAiChoice(Pick(
            (range.LaunchForwardPercent, FighterAction.LaunchForward),
            (range.LaunchUpPercent, FighterAction.LaunchUp),
            (range.LaunchDownPercent, FighterAction.LaunchDown),
            ((range as FighterAiNearRange)?.StrikePercent ?? 0, FighterAction.Strike),
            (range.ShotPercent, FighterAction.Shoot),
            (range.ForwardPercent, FighterAction.Forward),
            (range.BackPercent, FighterAction.Back)));
    }

    private FighterAiChoice ActFar(FighterAiFarRange range, in FighterAiSituation situation)
    {
        FighterAction? action = Pick(
            (range.ShotPercent, FighterAction.Shoot),
            (range.ForwardPercent, FighterAction.Forward),
            (range.BackPercent, FighterAction.Back));
        bool lightsAura = action == FighterAction.Forward && situation.Ki >= range.AuraKi && Roll(range.AuraPercent);
        return new FighterAiChoice(action, lightsAura);
    }

    /// <summary>One draw between parts of 100; null for the rest.</summary>
    private FighterAction? Pick(params ReadOnlySpan<(int Percent, FighterAction Action)> parts)
    {
        double draw = random.NextDouble() * 100;
        foreach ((int percent, FighterAction action) in parts)
        {
            draw -= percent;
            if (draw < 0)
                return action;
        }

        return null;
    }

    private FighterAiCloseRange? CloseRange(FighterAiHabits habits, float distance)
        => distance < settings.NearDistance ? habits.Near : distance < settings.MediumDistance ? habits.Medium : null;

    /// <summary>A close target too high or too low counts as a far one.</summary>
    private FighterAiFarRange FarRange(FighterAiHabits habits, float distance)
        => distance < settings.FarDistance ? habits.Far : habits.VeryFar;
}
