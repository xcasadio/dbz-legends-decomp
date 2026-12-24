using System.Runtime.CompilerServices;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle.Contracts;
using DbzLegendsGame.Menus;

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
    public const string FighterRosterSchema = "dbz-legends.fighter-roster";
    public const string TeamSelectSettingsSchema = "dbz-legends.team-select-settings";
    public const int Version = 1;

    // The names of the documents in the catalog.
    public const string FlightSettingsName = "flight-settings";
    public const string FighterFlightName = "fighter-flight";
    public const string KiAttackSettingsName = "ki-attack-settings";
    public const string FighterKiAttacksName = "fighter-ki-attacks";
    public const string KiAttackAssetsName = "ki-attack-assets";
    public const string StageSettingsName = "stage-settings";
    public const string RulesName = "battle-rules";
    public const string HudSettingsName = "battle-hud-settings";
    public const string FighterAiProfilesName = "fighter-ai-profiles";
    public const string FighterAiVariantsName = "fighter-ai-variants";
    public const string FighterAiSettingsName = "fighter-ai-settings";
    public const string SuperScenesName = "super-scenes";
    public const string DefaultConfigurationName = "default-battle";
    public const string FighterRosterName = "fighter-roster";
    public const string TeamSelectSettingsName = "team-select-settings";
    public const string MeleeSettingsName = "melee-settings";
    public const string FighterMeleeName = "fighter-melee";
    public const string RulesName = "battle-rules";
    public const string HudSettingsName = "battle-hud-settings";

    private static readonly ConditionalWeakTable<TypedDataSchemaRegistry, object> Registered = new();

    /// <summary>The plugin calls it when it starts; a tool or a test, before it reads or writes a document. Further calls do nothing.</summary>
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
        schemas.Register<FighterRoster>(FighterRosterSchema, Version);
        schemas.Register<TeamSelectSettings>(TeamSelectSettingsSchema, Version);
    }

    /// <summary>The session of a running game. Without a choice in the menus, it plays the default battle of the project.</summary>
    public static GameSession SessionOf(CasaEngineGame game)
    {
        ArgumentNullException.ThrowIfNull(game);
        return GameSession.Of(game, () => Load<BattleConfiguration>(game.AssetContentManager, DefaultConfigurationName));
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
