using System.Text.Json.Serialization;

namespace DbzLegendsGame.Battle.Contracts;

/// <summary>The levels of the menu of the game.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<BattleDifficulty>))]
public enum BattleDifficulty
{
    Normal,
    Super,
    Potara,
}
