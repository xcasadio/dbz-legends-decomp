using System.Text.Json;
using System.Text.Json.Nodes;
using CasaEngine.Framework.Assets.Data;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class MeleeDataTests
{
    private static readonly FighterMeleeTable Table = new() { Fighters = [MeleeValues.First, MeleeValues.First with { Number = 2 }] };

    private static JsonObject Json<T>(T data) => JsonSerializer.SerializeToNode(data)!.AsObject();

    [Fact]
    public void The_schemas_are_registered_once()
    {
        var schemas = new TypedDataSchemaRegistry();
        BattleData.Register(schemas);
        Assert.Throws<InvalidOperationException>(() => schemas.Register<BattleMeleeSettings>(BattleData.MeleeSettingsSchema, BattleData.Version));
        Assert.Throws<InvalidOperationException>(() => schemas.Register<FighterMeleeTable>(BattleData.FighterMeleeSchema, BattleData.Version));
    }

    [Fact]
    public void The_data_is_read_back_as_it_was_written()
    {
        JsonObject settings = Json(MeleeValues.Settings), table = Json(Table);
        Assert.True(JsonNode.DeepEquals(settings, Json(settings.Deserialize<BattleMeleeSettings>()!)));
        Assert.True(JsonNode.DeepEquals(table, Json(table.Deserialize<FighterMeleeTable>()!)));
        Assert.Equal(MeleeValues.Settings.LaunchUp, settings.Deserialize<BattleMeleeSettings>()!.Of(FighterAction.LaunchUp));
        Assert.Equal(1400, table.Deserialize<FighterMeleeTable>()!.Of(2).Ki.Of(FighterAction.LaunchUp));
    }

    [Theory]
    [InlineData("CatchDistance", "", 0)]
    [InlineData("Strike", "HitEndSeconds", 0)]
    [InlineData("LaunchUp", "MissSeconds", 0.1)]
    [InlineData("LaunchDown", "ApproachSeconds", -1)]
    [InlineData("Rush", "Blows", 0)]
    [InlineData("Rush", "Seconds", 1)]
    [InlineData("Chase", "Speed", 0)]
    [InlineData("Reactions", "StaggerSeconds", 0)]
    [InlineData("Combo", "Maximum", 1)]
    public void An_invalid_setting_is_refused(string field, string inner, double value)
    {
        JsonObject settings = Json(MeleeValues.Settings);
        JsonObject owner = inner == "" ? settings : settings[field]!.AsObject();
        string name = inner == "" ? field : inner;
        Assert.True(owner.ContainsKey(name));
        owner[name] = name is "Blows" or "Maximum" ? (int)value : value;
        Assert.Throws<JsonException>(() => settings.Deserialize<BattleMeleeSettings>());
    }

    [Fact]
    public void A_missing_value_is_refused()
    {
        JsonObject settings = Json(MeleeValues.Settings);
        settings["LaunchUp"]!.AsObject().Remove("StrikeDistance");
        Assert.Throws<JsonException>(() => settings.Deserialize<BattleMeleeSettings>());
    }

    [Fact]
    public void A_table_with_a_negative_cost_or_a_fighter_twice_is_refused()
    {
        JsonObject negative = Json(Table), twice = Json(Table), empty = Json(Table);
        negative["Fighters"]![1]!["Ki"]!["LaunchUp"] = -1;
        twice["Fighters"]![1]!["Number"] = 1;
        empty["Fighters"] = new JsonArray();
        Assert.Throws<JsonException>(() => negative.Deserialize<FighterMeleeTable>());
        Assert.Throws<JsonException>(() => twice.Deserialize<FighterMeleeTable>());
        Assert.Throws<JsonException>(() => empty.Deserialize<FighterMeleeTable>());
    }

    [Fact]
    public void An_unknown_fighter_or_attack_has_no_value()
    {
        Assert.Throws<KeyNotFoundException>(() => Table.Of(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeleeValues.First.Ki.Of(FighterAction.Guard));
        Assert.Throws<ArgumentOutOfRangeException>(() => MeleeValues.Settings.Of(FighterAction.RushForward));
    }
}
