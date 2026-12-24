using CasaEngine.Framework.Assets;

namespace DbzLegendsGame.Battle;

/// <summary>Everything a battle reads from the project.</summary>
public sealed record BattleDocuments
{
    public required BattleRules Rules { get; init; }
    public required BattleStageSettings Stage { get; init; }
    public required BattleFlightSettings Flight { get; init; }
    public required FighterFlightTable FighterFlights { get; init; }
    public required BattleMeleeSettings Melee { get; init; }
    public required FighterMeleeTable FighterMelees { get; init; }
    public required BattleAiData Ai { get; init; }
    public required SuperSceneTable SuperScenes { get; init; }
    public required BattleHudSettings Hud { get; init; }
    public required BattleKiDocuments Ki { get; init; }

    /// <exception cref="InvalidOperationException">The project does not have one of the documents.</exception>
    public static BattleDocuments Load(AssetContentManager assets)
    {
        ArgumentNullException.ThrowIfNull(assets);
        return new BattleDocuments
        {
            Rules = BattleData.Load<BattleRules>(assets, BattleData.RulesName),
            Stage = BattleData.Load<BattleStageSettings>(assets, BattleData.StageSettingsName),
            Flight = BattleData.Load<BattleFlightSettings>(assets, BattleData.FlightSettingsName),
            FighterFlights = BattleData.Load<FighterFlightTable>(assets, BattleData.FighterFlightName),
            Melee = BattleData.Load<BattleMeleeSettings>(assets, BattleData.MeleeSettingsName),
            FighterMelees = BattleData.Load<FighterMeleeTable>(assets, BattleData.FighterMeleeName),
            Ai = new BattleAiData(
                BattleData.Load<FighterAiSettings>(assets, BattleData.FighterAiSettingsName),
                BattleData.Load<FighterAiVariants>(assets, BattleData.FighterAiVariantsName),
                BattleData.Load<FighterAiProfileTable>(assets, BattleData.FighterAiProfilesName)),
            SuperScenes = BattleData.Load<SuperSceneTable>(assets, BattleData.SuperScenesName),
            Hud = BattleData.Load<BattleHudSettings>(assets, BattleData.HudSettingsName),
            Ki = BattleKiDocuments.Load(assets),
        };
    }
}
