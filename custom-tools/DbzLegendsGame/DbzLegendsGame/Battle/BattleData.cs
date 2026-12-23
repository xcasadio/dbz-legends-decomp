using System.Runtime.CompilerServices;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The typed data documents of the battle, written by the converter and read by the game.</summary>
public static class BattleData
{
    public const string FlightSettingsSchema = "dbz-legends.battle-flight-settings";
    public const string FighterFlightSchema = "dbz-legends.fighter-flight";
    public const string KiAttackSettingsSchema = "dbz-legends.ki-attack-settings";
    public const string FighterKiAttackSchema = "dbz-legends.fighter-ki-attack";
    public const string KiAttackAssetsSchema = "dbz-legends.ki-attack-assets";
    public const string FighterAiProfilesSchema = "dbz-legends.fighter-ai-profiles";
    public const string FighterAiVariantsSchema = "dbz-legends.fighter-ai-variants";
    public const string FighterAiSettingsSchema = "dbz-legends.fighter-ai-settings";
    public const string SuperScenesSchema = "dbz-legends.super-scenes";
    public const string RulesSchema = "dbz-legends.battle-rules";
    public const string HudSettingsSchema = "dbz-legends.battle-hud-settings";
    public const string ConfigurationSchema = "dbz-legends.battle-configuration";
    public const string MeleeSettingsSchema = "dbz-legends.battle-melee-settings";
    public const string FighterMeleeSchema = "dbz-legends.fighter-melee";
    public const string StageSettingsSchema = "dbz-legends.battle-stage-settings";
    public const int Version = 1;

    // The names of the documents in the catalog.
    public const string FlightSettingsName = "flight-settings";
    public const string FighterFlightName = "fighter-flight";
    public const string KiAttackSettingsName = "ki-attack-settings";
    public const string FighterKiAttacksName = "fighter-ki-attacks";
    public const string KiAttackAssetsName = "ki-attack-assets";
    public const string StageSettingsName = "stage-settings";
    public const string MeleeSettingsName = "melee-settings";
    public const string FighterMeleeName = "fighter-melee";

    private static readonly ConditionalWeakTable<TypedDataSchemaRegistry, object> Registered = new();

    /// <summary>To call before a content manager loads a document of the battle. Further calls do nothing.</summary>
    public static void Register(TypedDataSchemaRegistry schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        if (!Registered.TryAdd(schemas, schemas))
            return;
        schemas.Register<BattleFlightSettings>(FlightSettingsSchema, Version);
        schemas.Register<FighterFlightTable>(FighterFlightSchema, Version);
        schemas.Register<KiAttackSettings>(KiAttackSettingsSchema, Version);
        schemas.Register<FighterKiAttackTable>(FighterKiAttackSchema, Version);
        schemas.Register<KiAttackAssets>(KiAttackAssetsSchema, Version);
        schemas.Register<FighterAiProfileTable>(FighterAiProfilesSchema, Version);
        schemas.Register<FighterAiVariants>(FighterAiVariantsSchema, Version);
        schemas.Register<FighterAiSettings>(FighterAiSettingsSchema, Version);
        schemas.Register<SuperSceneTable>(SuperScenesSchema, Version);
        schemas.Register<BattleRules>(RulesSchema, Version);
        schemas.Register<BattleHudSettings>(HudSettingsSchema, Version);
        schemas.Register<BattleConfiguration>(ConfigurationSchema, Version);
        schemas.Register<BattleMeleeSettings>(MeleeSettingsSchema, Version);
        schemas.Register<FighterMeleeTable>(FighterMeleeSchema, Version);
        schemas.Register<BattleStageSettings>(StageSettingsSchema, Version);
    }

    /// <summary>Reads a document of the project.</summary>
    /// <exception cref="InvalidOperationException">The project has no such document.</exception>
    public static T Load<T>(AssetContentManager assets, string name) where T : class
    {
        ArgumentNullException.ThrowIfNull(assets);
        AssetInfo info = AssetCatalog.Get(name) ?? throw new InvalidOperationException($"The project has no document '{name}'.");
        Register(assets.TypedDataSchemas);
        using AssetHandle<TypedDataAsset> handle = assets.Acquire<TypedDataAsset>(info.Id);
        return handle.Asset.ReadData<T>();
    }
}
