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
        BattleFlightDataWriter.Save(SettingsPath, BattleData.MeleeSettingsSchema, melee.Settings, stepsPerSecond);
        BattleFlightDataWriter.Save(FightersPath, BattleData.FighterMeleeSchema, melee.Fighters, stepsPerSecond);
    }
}
