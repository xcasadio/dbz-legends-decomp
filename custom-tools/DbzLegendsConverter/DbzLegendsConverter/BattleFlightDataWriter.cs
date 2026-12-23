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

    // A design value, not one of the game: its curve comes from the length of its steps. With 20 degrees a dash gains 257
    // units; from 120 units it goes half around the opponent, as in the game (design, decision 3).
    private const float SideDashDegrees = 20;

    private const double AngleUnitsPerDegree = 4096.0 / 360;

    public static BattleFlightSettings Settings(BattleFlightConstants constants, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(constants);
        return new BattleFlightSettings
        {
            AccelerationSeconds = (float)(BattleFlightConstants.SpeedRampParts / stepsPerSecond),
            AuraSpeedFactor = (float)BattleFlightConstants.AuraSpeedFactor,
            ApproachDistance = constants.ApproachDistance,
            DashSpeed = (float)(constants.DashSpeed * stepsPerSecond),
            DashSeconds = (float)(constants.DashSteps / stepsPerSecond),
            SideDashDegrees = SideDashDegrees,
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
        Save(SettingsPath, BattleData.FlightSettingsSchema, Settings(constants, stepsPerSecond), stepsPerSecond);
        Save(FightersPath, BattleData.FighterFlightSchema, Fighters(constants, stepsPerSecond), stepsPerSecond);
    }

    /// <summary>Writes a document of the battle and adds it to the catalog.</summary>
    /// <param name="source">Where the values come from; VS.EXE when it is not given.</param>
    internal static void Save<T>(string path, string schema, T data, double stepsPerSecond, string source = ConverterInputs.VsExe) where T : class
    {
        System.IO.Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, Directory));
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        var provenance = new JObject { ["source"] = source, ["steps_per_second"] = stepsPerSecond };
        TypedDataAsset asset = TypedDataAssetSerializer.Create(schemas, Ids.For("data:" + path), schema, BattleData.Version, data, provenance);
        EditorAssetWriterService.SaveAsset(path, asset);
        EditorAssetCatalogService.Add(asset.Id, Path.GetFileNameWithoutExtension(path), path);
    }
}
