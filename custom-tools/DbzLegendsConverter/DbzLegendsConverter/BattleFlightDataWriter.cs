using CasaEngine.EditorServices;
using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the flight values for the gameplay assembly, in seconds, as two typed data documents. The catalog is not saved
/// here: the project writer saves it once.
/// </summary>
public static class BattleFlightDataWriter
{
    public const string Directory = "Battle";
    public static readonly string SettingsPath = Path.Combine(Directory, "flight-settings.typeddata");
    public static readonly string FightersPath = Path.Combine(Directory, "fighter-flight.typeddata");

    // The game runs through 1 + 1 + 2 + 3 + 4 quarters of its maximum speed in the first 5 steps: 2.25 steps late on the
    // maximum. A constant acceleration has the same delay when it lasts twice as long.
    private const double AccelerationSteps = 4.5;

    // The game aims a side dash from the place of the previous step. Counted from the middle of each step of a continuous
    // movement, this delay gives the same curve (design, decision 3).
    private const double DashAimDelaySteps = 1.5;

    private const double AngleUnitsPerDegree = 4096.0 / 360;

    public static BattleFlightSettings Settings(BattleFlightConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        return new BattleFlightSettings
        {
            AccelerationSeconds = (float)(AccelerationSteps / stepsPerSecond),
            AuraSpeedFactor = (float)BattleFlightConstants.AuraSpeedFactor,
            ApproachDistance = constants.ApproachDistance,
            DashSpeed = (float)(constants.DashSpeed * stepsPerSecond),
            DashSeconds = (float)(constants.DashSteps / stepsPerSecond),
            DashAimDelaySeconds = (float)(DashAimDelaySteps / stepsPerSecond),
            // The game turns up from the opponent, over the vertical: the rest of the half turn is the slope.
            BackDashDegrees = (float)(180 + constants.DashDownAngle / AngleUnitsPerDegree),
            StartKi = constants.StartKi,
            MaximumKi = constants.KiMaximum,
            ChargeKiPerSecond = (float)(constants.KiChargeStep * stepsPerSecond),
            ExhaustionKi = constants.ExhaustionThreshold,
            ExhaustionSeconds = (float)(constants.ExhaustionSteps / stepsPerSecond),
            RecoveredKi = constants.ExhaustionEndKi,
        };
    }

    public static FighterFlightTable Fighters(BattleFlightConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        return new FighterFlightTable
        {
            Fighters = constants.Fighters.Select(fighter => new FighterFlightStats
            {
                Number = fighter.Number,
                ForwardSpeed = (float)(fighter.ForwardSpeed * stepsPerSecond),
                BackSpeed = (float)(fighter.BackSpeed * stepsPerSecond),
                AuraKiPerSecond = (float)(fighter.AuraCost * stepsPerSecond),
            }).ToArray(),
        };
    }

    public static void Write(BattleFlightConstants constants, double stepsPerSecond)
    {
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Directory));
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        Save(schemas, SettingsPath, BattleData.FlightSettingsSchema, Settings(constants, stepsPerSecond), stepsPerSecond);
        Save(schemas, FightersPath, BattleData.FighterFlightSchema, Fighters(constants, stepsPerSecond), stepsPerSecond);
    }

    private static void Save<T>(TypedDataSchemaRegistry schemas, string path, string schema, T data, double stepsPerSecond) where T : class
    {
        var provenance = new JObject { ["source"] = ConverterInputs.VsExe, ["steps_per_second"] = stepsPerSecond };
        TypedDataAsset asset = TypedDataAssetSerializer.Create(schemas, Ids.For("data:" + path), schema, BattleData.Version, data, provenance);
        EditorAssetWriterService.SaveAsset(path, asset);
        EditorAssetCatalogService.Add(asset.Id, Path.GetFileNameWithoutExtension(path), path);
    }
}
