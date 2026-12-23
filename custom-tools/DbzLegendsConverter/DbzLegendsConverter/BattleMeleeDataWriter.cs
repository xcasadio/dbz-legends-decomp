using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle;

namespace DbzLegendsConverter;

/// <summary>
/// Writes the values of the melee for the gameplay assembly as two typed data documents. The catalog is not saved here: the
/// project writer saves it once.
/// </summary>
public static class BattleMeleeDataWriter
{
    public static readonly string SettingsPath = Path.Combine(BattleFlightDataWriter.Directory, BattleData.MeleeSettingsName + ".typeddata");
    public static readonly string FightersPath = Path.Combine(BattleFlightDataWriter.Directory, BattleData.FighterMeleeName + ".typeddata");

    public static void Write(BattleMeleeSource melee, double stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(melee);
        Directory.CreateDirectory(Path.Combine(EngineEnvironment.ProjectPath, BattleFlightDataWriter.Directory));
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        BattleFlightDataWriter.Save(schemas, SettingsPath, BattleData.MeleeSettingsSchema, melee.Settings, stepsPerSecond);
        BattleFlightDataWriter.Save(schemas, FightersPath, BattleData.FighterMeleeSchema, melee.Fighters, stepsPerSecond);
    }
}
