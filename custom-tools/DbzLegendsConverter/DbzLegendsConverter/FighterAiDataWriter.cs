using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the habits of the fighters driven by the game, in seconds, as three typed data documents. The catalog is not saved
/// here: the project writer saves it once.
/// </summary>
public static class FighterAiDataWriter
{
    public static readonly string ProfilesPath = Path.Combine(BattleFlightDataWriter.Directory, "fighter-ai-profiles.typeddata");
    public static readonly string VariantsPath = Path.Combine(BattleFlightDataWriter.Directory, "fighter-ai-variants.typeddata");
    public static readonly string SettingsPath = Path.Combine(BattleFlightDataWriter.Directory, "fighter-ai-settings.typeddata");

    // The bits of a byte of the game are its memory of the last actions.
    private const int MemoryLength = 8;

    // The game makes a choice at each step, and its chances only have a meaning at that rate. 0.05 s is that length, rounded.
    private const float DecisionSeconds = 0.05f;

    // The game draws at each step with a chance that grows by 1 out of 100. One draw with this spread gives the same mean
    // delay, 0.56 s (design, decision 5).
    private const float FollowUpSpreadSeconds = 0.45f;

    // Not as in the game, where it is an accident (design, decision 6).
    private const bool ActiveFighterCounters = true;

    private const int KiHundred = 100;

    public static FighterAiProfileTable Profiles(FighterAiConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        return new FighterAiProfileTable
        {
            Profiles = (from difficulty in Enumerable.Range(0, FighterAiConstants.DifficultyCount)
                        from fighter in Enumerable.Range(1, BattleFlightConstants.FighterCount)
                        select Profile(difficulty, fighter, constants.Profile(difficulty, fighter))).ToArray(),
        };
    }

    public static FighterAiVariants Variants(FighterAiConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        var rows = new Rows(stepsPerSecond);
        IReadOnlyList<IReadOnlyList<byte[]>> variants = constants.Variants;
        IReadOnlyList<byte[]> alert = constants.Alert;
        return new FighterAiVariants
        {
            Defenses = variants[0].Select(rows.Defense).ToArray(),
            ReactionSeconds = variants[1].Select(row => rows.Seconds(row[0])).ToArray(),
            Auras = variants[2].Select(Rows.Aura).ToArray(),
            Near = variants[3].Select(rows.Near).ToArray(),
            Medium = variants[4].Select(rows.Medium).ToArray(),
            Far = variants[5].Select(rows.Far).ToArray(),
            VeryFar = variants[6].Select(rows.Far).ToArray(),
            ComboPercents = variants[7].Select(Rows.Percents).ToArray(),
            FollowUps = variants[8].Select(Rows.FollowUps).ToArray(),
            Alert = new FighterAiHabits
            {
                Defense = rows.Defense(alert[0]),
                ReactionSeconds = rows.Seconds(alert[1][0]),
                Aura = Rows.Aura(alert[2]),
                Near = rows.Near(alert[3]),
                Medium = rows.Medium(alert[4]),
                Far = rows.Far(alert[5]),
                VeryFar = rows.Far(alert[6]),
                ComboPercents = Rows.Percents(alert[7]),
                FollowUps = Rows.FollowUps(alert[8]),
            },
        };
    }

    public static FighterAiSettings Settings(FighterAiConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        float Seconds(int steps) => (float)(steps / stepsPerSecond);
        return new FighterAiSettings
        {
            NearDistance = constants.NearDistance,
            MediumDistance = constants.MediumDistance,
            FarDistance = constants.FarDistance,
            HeightGap = constants.HeightGap,
            DecisionSeconds = DecisionSeconds,
            HesitationSeconds = Seconds(constants.HesitationSteps),
            GuardSeconds = Seconds(constants.GuardSteps),
            RetreatSeconds = Seconds(constants.RetreatSteps),
            FullKi = constants.FullKi * KiHundred,
            EvadeKi = constants.EvadeKi * KiHundred,
            CounterAttackerKi = constants.CounterAttackerKi,
            ActiveFighterCounters = ActiveFighterCounters,
            FollowUpSpreadSeconds = FollowUpSpreadSeconds,
            AlertLaunchSeconds = Seconds(constants.AlertLaunchSteps),
            AlertRushSeconds = Seconds(constants.AlertRushSteps),
            MemoryLength = MemoryLength,
            ShotRepeats = constants.ShotRepeats,
            StrikeRepeats = constants.StrikeRepeats,
            LaunchRepeats = constants.LaunchRepeats,
            ShotAlertSeconds = Seconds(constants.ShotAlertSteps),
            StrikeAlertSeconds = Seconds(constants.StrikeAlertSteps),
            LaunchAlertSeconds = Seconds(constants.LaunchAlertSteps),
            RetaliationSeconds = Seconds(constants.RetaliationSteps),
            Difficulties =
            [
                Difficulty(constants.NormalAlertPercent, constants.NormalEvadeBonus, constants.NormalCounterBonus, sparesTiredAttacker: false),
                Difficulty(constants.SuperAlertPercent, constants.SuperEvadeBonus, constants.SuperCounterBonus, sparesTiredAttacker: true),
                Difficulty(constants.PotaraAlertPercent, constants.PotaraEvadeBonus, constants.PotaraCounterBonus, sparesTiredAttacker: true),
            ],
        };
    }

    public static void Write(FighterAiConstants constants, double stepsPerSecond)
    {
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, BattleFlightDataWriter.Directory));
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        Save(ProfilesPath, BattleData.FighterAiProfilesSchema, Profiles(constants));
        Save(VariantsPath, BattleData.FighterAiVariantsSchema, Variants(constants, stepsPerSecond));
        Save(SettingsPath, BattleData.FighterAiSettingsSchema, Settings(constants, stepsPerSecond));

        void Save<T>(string path, string schema, T data) where T : class
        {
            var provenance = new JObject { ["source"] = ConverterInputs.VsExe, ["steps_per_second"] = stepsPerSecond };
            TypedDataAsset asset = TypedDataAssetSerializer.Create(schemas, Ids.For("data:" + path), schema, BattleData.Version, data, provenance);
            EditorAssetWriterService.SaveAsset(path, asset);
            EditorAssetCatalogService.Add(asset.Id, Path.GetFileNameWithoutExtension(path), path);
        }
    }

    private static FighterAiProfile Profile(int difficulty, int fighter, byte[] row) => new()
    {
        Difficulty = difficulty,
        Fighter = fighter,
        Defense = row[0],
        Reaction = row[1],
        Aura = row[2],
        Near = row[3],
        Medium = row[4],
        Far = row[5],
        VeryFar = row[6],
        Combo = row[7],
        FollowUp = row[8],
    };

    private static FighterAiDifficulty Difficulty(int alertPercent, int evadeBonus, int counterBonus, bool sparesTiredAttacker) => new()
    {
        AlertPercent = alertPercent,
        EvadeBonus = evadeBonus,
        CounterBonus = counterBonus,
        SparesTiredAttacker = sparesTiredAttacker,
    };

    /// <summary>Gives their names to the bytes of the rows.</summary>
    private sealed class Rows(double stepsPerSecond)
    {
        public float Seconds(byte steps) => (float)(steps / stepsPerSecond);

        public FighterAiDefense Defense(byte[] row) => new()
        {
            EvadeDelaySeconds = Seconds(row[0]),
            EvadePercent = row[1],
            CounterPercent = row[2],
        };

        public static FighterAiAura Aura(byte[] row) => new()
        {
            Hit = AuraLimit(row, 0),
            Attacking = AuraLimit(row, 2),
            Moving = AuraLimit(row, 4),
            Idle = AuraLimit(row, 6),
        };

        public FighterAiNearRange Near(byte[] row) => new()
        {
            LowKi = Ki(row[0]),
            RetreatPercent = row[1],
            RetreatAuraPercent = row[2],
            GuardPercent = row[3],
            RushDelaySeconds = Seconds(row[4]),
            RushForwardPercent = row[5],
            RushClockwisePercent = row[6],
            RushCounterclockwisePercent = row[7],
            LaunchForwardPercent = row[8],
            LaunchUpPercent = row[9],
            LaunchDownPercent = row[10],
            StrikePercent = row[11],
            ShotPercent = row[12],
            ForwardPercent = row[13],
            BackPercent = row[14],
            ShotSeconds = Seconds(row[15]),
            MoveSeconds = Seconds(row[16]),
        };

        public FighterAiCloseRange Medium(byte[] row) => new()
        {
            LowKi = Ki(row[0]),
            RetreatPercent = row[1],
            RetreatAuraPercent = row[2],
            GuardPercent = row[3],
            LaunchForwardPercent = row[4],
            LaunchUpPercent = row[5],
            LaunchDownPercent = row[6],
            ShotPercent = row[7],
            ForwardPercent = row[8],
            BackPercent = row[9],
            ShotSeconds = Seconds(row[10]),
            MoveSeconds = Seconds(row[11]),
        };

        public FighterAiFarRange Far(byte[] row) => new()
        {
            LowKi = Ki(row[0]),
            ChargePercent = row[1],
            ShotPercent = row[2],
            ForwardPercent = row[3],
            BackPercent = row[4],
            ShotSeconds = Seconds(row[5]),
            MoveSeconds = Seconds(row[6]),
            AuraKi = Ki(row[7]),
            AuraPercent = row[8],
        };

        public static IReadOnlyList<int> Percents(byte[] row) => row.Select(value => (int)value).ToArray();

        public static FighterAiFollowUps FollowUps(byte[] row) => new()
        {
            LaunchForward = FollowUp(row, 0),
            LaunchUp = FollowUp(row, 1),
            LaunchDown = FollowUp(row, 2),
            RushForward = FollowUp(row, 3),
            RushClockwise = FollowUp(row, 4),
            RushCounterclockwise = FollowUp(row, 5),
        };

        private static FighterAiFollowUp FollowUp(byte[] rows, int previous)
        {
            ReadOnlySpan<byte> row = rows.AsSpan(previous * 6, 6);
            return new FighterAiFollowUp
            {
                LaunchForwardPercent = row[0],
                LaunchUpPercent = row[1],
                LaunchDownPercent = row[2],
                RushForwardPercent = row[3],
                RushClockwisePercent = row[4],
            };
        }

        private static FighterAiAuraLimit AuraLimit(byte[] row, int start) => new() { Ki = Ki(row[start]), Percent = row[start + 1] };

        private static float Ki(byte hundreds) => hundreds * KiHundred;
    }
}
