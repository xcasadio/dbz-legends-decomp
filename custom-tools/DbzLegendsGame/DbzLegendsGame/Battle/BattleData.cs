using CasaEngine.Framework.Assets.Data;

namespace DbzLegendsGame.Battle;

/// <summary>The typed data documents of the battle, written by the converter and read by the game.</summary>
public static class BattleData
{
    public const string FlightSettingsSchema = "dbz-legends.battle-flight-settings";
    public const string FighterFlightSchema = "dbz-legends.fighter-flight";
    public const string KiAttackSettingsSchema = "dbz-legends.ki-attack-settings";
    public const string FighterKiAttackSchema = "dbz-legends.fighter-ki-attack";
    public const string FighterAiProfilesSchema = "dbz-legends.fighter-ai-profiles";
    public const string FighterAiVariantsSchema = "dbz-legends.fighter-ai-variants";
    public const string FighterAiSettingsSchema = "dbz-legends.fighter-ai-settings";
    public const string SuperScenesSchema = "dbz-legends.super-scenes";
    public const int Version = 1;

    /// <summary>To call once per content manager, before it loads a document of the battle.</summary>
    public static void Register(TypedDataSchemaRegistry schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        schemas.Register<BattleFlightSettings>(FlightSettingsSchema, Version);
        schemas.Register<FighterFlightTable>(FighterFlightSchema, Version);
        schemas.Register<KiAttackSettings>(KiAttackSettingsSchema, Version);
        schemas.Register<FighterKiAttackTable>(FighterKiAttackSchema, Version);
        schemas.Register<FighterAiProfileTable>(FighterAiProfilesSchema, Version);
        schemas.Register<FighterAiVariants>(FighterAiVariantsSchema, Version);
        schemas.Register<FighterAiSettings>(FighterAiSettingsSchema, Version);
        schemas.Register<SuperSceneTable>(SuperScenesSchema, Version);
    }
}
