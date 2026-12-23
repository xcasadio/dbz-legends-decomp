using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle.Contracts;

namespace DbzLegendsGame.Battle;

/// <summary>The typed data documents of the battle, written by the converter and read by the game.</summary>
public static class BattleData
{
    public const string FlightSettingsSchema = "dbz-legends.battle-flight-settings";
    public const string FighterFlightSchema = "dbz-legends.fighter-flight";
    public const string RulesSchema = "dbz-legends.battle-rules";
    public const string HudSettingsSchema = "dbz-legends.battle-hud-settings";
    public const string ConfigurationSchema = "dbz-legends.battle-configuration";
    public const int Version = 1;

    /// <summary>To call once per content manager, before it loads a document of the battle.</summary>
    public static void Register(TypedDataSchemaRegistry schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        schemas.Register<BattleFlightSettings>(FlightSettingsSchema, Version);
        schemas.Register<FighterFlightTable>(FighterFlightSchema, Version);
        schemas.Register<BattleRules>(RulesSchema, Version);
        schemas.Register<BattleHudSettings>(HudSettingsSchema, Version);
        schemas.Register<BattleConfiguration>(ConfigurationSchema, Version);
    }
}
