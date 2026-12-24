using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the rules of the teams, the values of the display and the battle that opens without a menu, as three typed data
/// documents. The catalog is not saved here: the project writer saves it once.
/// </summary>
public static class BattleRulesDataWriter
{
    public static readonly string RulesPath = Path.Combine(BattleFlightDataWriter.Directory, "battle-rules.typeddata");
    public static readonly string HudSettingsPath = Path.Combine(BattleFlightDataWriter.Directory, "battle-hud-settings.typeddata");
    public static readonly string DefaultBattlePath = Path.Combine(BattleFlightDataWriter.Directory, "default-battle.typeddata");

    // A choice of the project: one step of the game, in which it handles the blows of both fighters.
    private const float SimultaneousKnockOutSeconds = 0.05f;

    // A colour of the gauge scrolls by one pixel per step at least, and gains or loses one per step (0x8005C6E4).
    private const int GaugeScrollMinimum = 1, GaugeScrollChange = 1;

    /// <summary>A choice of the project, for a battle world opened without the menus: a player against the AI.</summary>
    public static BattleConfiguration DefaultBattle => BattleConfiguration.Create(
        new BattleTeam(BattleController.Player1, [1, 2, 3]), new BattleTeam(BattleController.Ai, [4, 5, 6]), arena: 4, BattleDifficulty.Normal);

    public static BattleRules Rules(BattleRulesConstants constants, BattleFlightConstants flight, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        ArgumentNullException.ThrowIfNull(flight);
        float Seconds(double steps) => (float)(steps / stepsPerSecond);
        // From the K.-O. to the step where the counter has this value.
        float Moment(int stepsLeft) => Seconds(constants.KnockOutSteps - stepsLeft);

        int flashSteps = constants.FlashStepsLeft - constants.FlashFadeStepsLeft;
        int flashLevel = flashSteps * constants.FlashRise;
        return new BattleRules
        {
            MaximumHealth = constants.MaximumHealth,
            Team1Places = constants.Team1Places.Select(Place).ToArray(),
            Team2Places = constants.Team2Places.Select(Place).ToArray(),
            EnteringSeconds = Seconds(flight.IntroSteps),
            BalanceLimit = constants.BalanceLimit,
            OneAgainstThreeFactor = constants.OneAgainstThree / (float)BattleRulesConstants.AdvantageDivisor,
            TwoAgainstThreeFactor = constants.TwoAgainstThree / (float)BattleRulesConstants.AdvantageDivisor,
            OneAgainstTwoFactor = constants.OneAgainstTwo / (float)BattleRulesConstants.AdvantageDivisor,
            KnockOutSeconds = Seconds(constants.KnockOutSteps),
            SimultaneousKnockOutSeconds = SimultaneousKnockOutSeconds,
            KnockOutEffect = new KnockOutEffect
            {
                BlinkStart = Moment(constants.BlinkStepCount - 1 - constants.BlinkEndOffset),
                BlinkEnd = Moment(-constants.BlinkEndOffset),
                BlinkSeconds = Seconds(1),
                BrightenStart = Moment(constants.BrightenLimit - 1),
                BrightenPerSecond = (float)(constants.BrightenStep * stepsPerSecond / BattleRulesConstants.PlainColor),
                FlashStart = Moment(constants.FlashStepsLeft),
                FlashPeak = Moment(constants.FlashFadeStepsLeft),
                // The white of the game is a texture, which its plain colour leaves as it is: a higher level makes it stronger.
                FlashStrength = flashLevel / (float)BattleRulesConstants.PlainColor,
                FlashFadeSeconds = Seconds(flashLevel / (double)constants.FlashFall),
            },
            StartFadeSeconds = Seconds(constants.StartFadeLevel / (double)constants.StartFadeStep),
            EndFadeSeconds = Seconds(constants.EndFadeLevel / (double)constants.EndFadeStep),
            Music = new BattleMusicSettings
            {
                FirstSequence = constants.FirstMusic,
                SequenceCount = constants.MusicMask + 1,
                // The files already have the volume of the fight. The loudness of the console is the square of its volume.
                OpeningVolume = (float)Math.Pow(constants.OpeningMusicVolume / (double)constants.MusicVolume, 2),
                RampSeconds = Seconds(constants.MusicRampSteps),
                SuperAttackFadeSeconds = Seconds(constants.SuperAttackMusicSteps),
            },
        };
    }

    public static BattleHudSettings HudSettings(BattleRulesConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        float PerSecond(int perStep) => (float)(perStep * stepsPerSecond);
        return new BattleHudSettings
        {
            HealthFastPerSecond = PerSecond(-constants.HealthFastStep),
            HealthFastGap = constants.HealthFastGap,
            HealthSlowPerSecond = PerSecond(-constants.HealthSlowStep),
            FaceSeconds = (float)(constants.FaceSteps / stepsPerSecond),
            MinimumCombo = constants.FirstRecord + 1,
            MaximumCombo = constants.MaximumCombo,
            RecordMoveSeconds = (float)(constants.RecordMoveEnd / constants.RecordMoveStep / stepsPerSecond),
            RecordHoldSeconds = (float)(constants.RecordHoldSteps / stepsPerSecond),
            GaugeScrollMinimum = PerSecond(GaugeScrollMinimum),
            GaugeScrollMaximum = PerSecond(constants.GaugeScrollMaximum),
            GaugeScrollAcceleration = (float)(GaugeScrollChange * stepsPerSecond * stepsPerSecond),
            GaugeFollowPerSecond = PerSecond(constants.GaugeFollowStep),
            GaugeScrollLength = BattleRulesConstants.GradientColors,
        };
    }

    public static void Write(BattleRulesConstants constants, BattleFlightConstants flight, double stepsPerSecond)
    {
        BattleFlightDataWriter.Save(RulesPath, BattleData.RulesSchema, Rules(constants, flight, stepsPerSecond), stepsPerSecond);
        BattleFlightDataWriter.Save(HudSettingsPath, BattleData.HudSettingsSchema, HudSettings(constants, stepsPerSecond), stepsPerSecond);
        BattleFlightDataWriter.Save(DefaultBattlePath, BattleData.ConfigurationSchema, DefaultBattle, stepsPerSecond, source: "a choice of the project");
    }

    // ADR-0004: from the axes of the game to those of the engine.
    private static BattlePlace Place(GamePoint place) => new(place.X, -place.Y, -place.Z);
}
