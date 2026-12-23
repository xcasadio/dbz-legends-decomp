using DbzLegendsGame.Battle;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the values of the ki blasts and of the aura for the gameplay assembly, in seconds, as two typed data documents. The
/// catalog is not saved here: the project writer saves it once.
/// </summary>
public static class KiAttackDataWriter
{
    public static readonly string SettingsPath = Path.Combine(BattleFlightDataWriter.Directory, "ki-attack-settings.typeddata");
    public static readonly string FightersPath = Path.Combine(BattleFlightDataWriter.Directory, "fighter-ki-attacks.typeddata");

    // A design value: the game looks for a contact along a line without thickness (design, decision 3).
    private const float BlastRadius = 1;

    private const float One = KiAttackConstants.One;
    private const float DegreesPerUnit = 360 / One;

    // 1 in the colours of the console, which can go over it.
    private const float FullColor = 0x80;

    public static KiAttackSettings Settings(KiAttackConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        float Seconds(double steps) => (float)(steps / stepsPerSecond);
        return new KiAttackSettings
        {
            ChargeSeconds = Seconds(constants.ChargeSteps),
            MinimumShots = constants.MinimumShots,
            ShotsPerSecond = (float)stepsPerSecond,
            BlastSpeed = (float)(constants.BlastSpeed * stepsPerSecond),
            BlastSeconds = Seconds(constants.BlastLifeSteps),
            BlastRadius = BlastRadius,
            Spreads =
            [
                new KiBlastSpread(0, 0, 0),
                new KiBlastSpread(Seconds(KiAttackConstants.SmallSpreadCharge), KiAttackConstants.SmallSpread, KiAttackConstants.SmallSpread),
                new KiBlastSpread(Seconds(KiAttackConstants.LargeSpreadCharge), KiAttackConstants.LargeSpread, KiAttackConstants.LargeSpreadHeight),
            ],
            MaximumDeflectionDegrees = KiAttackConstants.DeflectionRange / 2 * DegreesPerUnit,
            LowAimDegrees = constants.AimDownSlope * DegreesPerUnit,
            HighAimDegrees = constants.AimUpSlope * DegreesPerUnit,
            Aura = Aura(constants, stepsPerSecond),
        };
    }

    public static FighterKiAttackTable Fighters(KiAttackSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new FighterKiAttackTable
        {
            Fighters = source.Constants.Fighters.Zip(source.Hands, (fighter, hands) => new FighterKiAttackStats
            {
                Number = fighter.Number,
                Shots = fighter.Shots,
                KiPerShot = fighter.KiPerShot,
                Power = fighter.Power,
                LevelHand = new HandPlace(hands.Level.Forward, hands.Level.Height),
                LowHand = new HandPlace(hands.Low.Forward, hands.Low.Height),
                HighHand = new HandPlace(hands.High.Forward, hands.High.Height),
                FlameWidth = fighter.FlameScale.X / One,
                FlameHeight = fighter.FlameScale.Y / One,
                AuraColor = fighter.AuraColor,
                MotionAura = Shape(fighter.MotionAura),
                UprightAura = Shape(fighter.UprightAura),
            }).ToArray(),
        };
    }

    public static void Write(KiAttackSource source, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(source);
        BattleFlightDataWriter.Save(SettingsPath, BattleData.KiAttackSettingsSchema, Settings(source.Constants, stepsPerSecond), stepsPerSecond);
        BattleFlightDataWriter.Save(FightersPath, BattleData.FighterKiAttackSchema, Fighters(source), stepsPerSecond);
    }

    private static AuraShape Shape(FighterAuraForm form) => new(form.Height, form.Scale.X / One, form.Scale.Z / One);

    /// <summary>The game changes the aura before it draws it: at the time 0, one step is already done.</summary>
    private static AuraSettings Aura(KiAttackConstants constants, double stepsPerSecond)
    {
        LinearRamp Ramp(double start, double perStep, double unit) => new((float)(start / unit), (float)(perStep * stepsPerSecond / unit));

        const int attackSpeeds = KiAttackConstants.AttackPulseRange - 1;
        return new AuraSettings
        {
            TurnDegreesPerSecond = (float)(-constants.AuraRotation * DegreesPerUnit * stepsPerSecond),
            Brightness = constants.AuraColor / FullColor,
            TrailBrightness = constants.TrailFrontColor / FullColor,
            MotionAppearSeconds = (float)(constants.MotionAppearSteps / stepsPerSecond),
            MotionAppearScale = Ramp(KiAttackConstants.MotionAppearScale, KiAttackConstants.MotionAppearScale, One),
            MotionAppearBrightness = Ramp(
                constants.MotionAppearColorStart + KiAttackConstants.MotionAppearColorStep, KiAttackConstants.MotionAppearColorStep, FullColor),
            TrailLength = Ramp(constants.TrailStartLength, constants.TrailGrowth, One),
            UprightAppear = Pulse(constants, constants.UprightAppearScale, constants.UprightAppearSpeed, constants.UprightAppearHeightSpeed, stepsPerSecond),
            WeakestAttackPulse = Pulse(constants, KiAttackConstants.One, constants.AttackPulseSpeedStart, constants.AttackPulseHeightSpeedStart, stepsPerSecond),
            StrongestAttackPulse = Pulse(constants, KiAttackConstants.One, constants.AttackPulseSpeedStart + attackSpeeds, constants.AttackPulseHeightSpeedStart + attackSpeeds, stepsPerSecond),
            PulseDeceleration = (float)(-constants.PulseSlowdown / One * stepsPerSecond * stepsPerSecond),
            FadeSeconds = (float)(constants.FadeSteps / stepsPerSecond),
            FadeBrightness = Ramp(constants.FadeColorStart + constants.FadeColorStep, constants.FadeColorStep, FullColor),
            MotionFadeScale = Ramp(KiAttackConstants.FadeScale, KiAttackConstants.FadeScale, One),
            UprightFadeScale = Ramp(-KiAttackConstants.FadeScale, -KiAttackConstants.FadeScale, One),
            UprightFadeHeightScale = Ramp(-KiAttackConstants.UprightFadeHeightScale, -KiAttackConstants.UprightFadeHeightScale, One),
        };
    }

    /// <summary>
    /// The game slows the pulse down, then moves it, once per step. A constant deceleration goes through the same sizes at
    /// every step when it starts with half a step of it already lost.
    /// </summary>
    private static AuraPulseStart Pulse(KiAttackConstants constants, int factor, int speed, int heightSpeed, double stepsPerSecond)
    {
        float PerSecond(int perStep) => (float)((perStep + constants.PulseSlowdown / 2.0) / One * stepsPerSecond);
        return new AuraPulseStart(factor / One, PerSecond(speed), PerSecond(heightSpeed));
    }
}
