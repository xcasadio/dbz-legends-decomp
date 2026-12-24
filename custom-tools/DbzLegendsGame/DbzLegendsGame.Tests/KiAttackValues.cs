using DbzLegendsGame.Battle;

namespace DbzLegendsGame.Tests;

/// <summary>The values of the ki attacks as VS.EXE has them (openspec/changes/add-fighter-ki-attacks, tasks 1.1 and 1.2), per
/// second. The converter tests check that the written ones are the same.</summary>
internal static class KiAttackValues
{
    private const double Step = FlightValues.Step;
    private const float One = 4096;

    public static readonly KiAttackSettings Settings = new()
    {
        ChargeSeconds = (float)(40 * Step),
        MinimumShots = 1,
        ShotsPerSecond = (float)(1 / Step),
        BlastSpeed = (float)(32 / Step),
        BlastSeconds = (float)(40 * Step),
        BlastRadius = 1,
        Spreads = [new KiBlastSpread(0, 0, 0), new KiBlastSpread((float)(10 * Step), 10, 10), new KiBlastSpread((float)(20 * Step), 20, 10)],
        MaximumDeflectionDegrees = 135,
        LowAimDegrees = 22.5f,
        HighAimDegrees = 45,
        Aura = new AuraSettings
        {
            TurnDegreesPerSecond = (float)(160 * 360 / One / Step),
            Brightness = 0.75f,
            TrailBrightness = 1.5f,
            MotionAppearSeconds = (float)(3 * Step),
            MotionAppearScale = PerStep(500, 500, One),
            MotionAppearBrightness = PerStep(0x60, 0x20, 0x80),
            TrailLength = PerStep(200, 500, One),
            UprightAppear = Pulse(0x11F4, 1000, 600),
            WeakestAttackPulse = Pulse(4096, 700, 300),
            StrongestAttackPulse = Pulse(4096, 1299, 899),
            PulseDeceleration = (float)(300 / One / Step / Step),
            FadeSeconds = (float)(10 * Step),
            FadeBrightness = PerStep(0x70, -0x10, 0x80),
            MotionFadeScale = PerStep(400, 400, One),
            UprightFadeScale = PerStep(-400, -400, One),
            UprightFadeHeightScale = PerStep(-200, -200, One),
        },
        Effects = new BattleEffectSettings
        {
            UnitsPerPixel = 1.125f,
            HitPlace = new EffectPlace(5, 25, 35),
            ChargeSparkPlace = new EffectPlace(20, 0, 70),
            ChargeSparkSeconds = (float)(2 * Step),
            DepthOffset = 100,
            MaximumAfterimages = 5,
            AfterimageSpacingSeconds = (float)Step,
            AfterimageSeconds = (float)(5 * Step),
        },
    };

    public static readonly FighterKiAttackStats First = Fighter(1, 20, 200, 1), Third = Fighter(3, 30, 150, 1);

    public static FighterEnergy Energy(float ki = 16000)
    {
        var energy = new FighterEnergy(FlightValues.Settings, FlightValues.First);
        energy.SetKi(ki);
        return energy;
    }

    private static LinearRamp PerStep(double start, double perStep, double unit) => new((float)(start / unit), (float)(perStep / unit / Step));

    private static AuraPulseStart Pulse(int factor, int speed, int heightSpeed)
        => new(factor / One, (float)((speed - 150) / One / Step), (float)((heightSpeed - 150) / One / Step));

    private static FighterKiAttackStats Fighter(int number, int shots, float ki, float power) => new()
    {
        Number = number,
        Shots = shots,
        KiPerShot = ki,
        Power = power,
        LevelHand = new HandPlace(30, 45),
        LowHand = new HandPlace(22, 26),
        HighHand = new HandPlace(20, 61),
        FlameWidth = 1.125f,
        FlameHeight = 1.125f,
        AuraColor = 0,
        MotionAura = new AuraShape(30, 2300 / One, 3000 / One),
        UprightAura = new AuraShape(20, 1800 / One, 2200 / One),
    };
}

/// <summary>Keeps what a volley launches, with the time of the battle.</summary>
internal sealed class RecordingLauncher : IKiBlastLauncher
{
    public List<(float Charge, int Shots)> Releases { get; } = [];
    public List<KiBlastShot> Shots { get; } = [];

    /// <summary>The departures, in seconds after the release.</summary>
    public List<double> Departures { get; } = [];

    /// <summary>The time since the release, at the end of the current update.</summary>
    public double Now { get; set; }

    public void Release(float charge, int shots) => Releases.Add((charge, shots));

    public void Launch(in KiBlastShot shot)
    {
        Shots.Add(shot);
        Departures.Add(Now - shot.Age);
    }
}
